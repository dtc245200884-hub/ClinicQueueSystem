
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClinicQueue.Persistence;
using ClinicQueue.Persistence.Entities;
using ClinicQueue.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Appointment.API.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth");

        // ĐĂNG KÝ BỆNH NHÂN
        group.MapPost("/register", async (
            RegisterRequest request,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ClinicQueueDbContext db,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var fullName = request.FullName?.Trim();
            var email = request.Email?.Trim();
            var phone = request.Phone?.Trim();

            if (string.IsNullOrWhiteSpace(fullName)
                || string.IsNullOrWhiteSpace(email)
                || string.IsNullOrWhiteSpace(phone)
                || string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.BadRequest(new
                {
                    message = "Vui lòng nhập đầy đủ thông tin."
                });
            }

            if (fullName.Length > 150
                || phone.Length > 20
                || email.Length > 256)
            {
                return Results.BadRequest(new
                {
                    message = "Thông tin nhập vào vượt quá độ dài cho phép."
                });
            }

            if (!new System.ComponentModel.DataAnnotations
                    .EmailAddressAttribute().IsValid(email))
            {
                return Results.BadRequest(new
                {
                    message = "Địa chỉ email không hợp lệ."
                });
            }

            var existingUser =
                await userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                return Results.Conflict(new
                {
                    message = "Email này đã được sử dụng."
                });
            }

            // Không tự động liên kết hồ sơ cũ chỉ dựa trên
            // họ tên và số điện thoại do chưa xác minh danh tính.
            var existingPatient = await db.Patients.AnyAsync(p =>
                p.FullName == fullName
                && p.Phone == phone,
                cancellationToken);

            if (existingPatient)
            {
                return Results.Conflict(new
                {
                    message =
                        "Thông tin trùng với hồ sơ bệnh nhân hiện có. "
                        + "Vui lòng liên hệ nhân viên để xác minh và liên kết tài khoản."
                });
            }

            // Đảm bảo Role Patient tồn tại.
            if (!await roleManager.RoleExistsAsync("Patient"))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole("Patient"));

                if (!roleResult.Succeeded)
                {
                    return Results.Problem(
                        title: "Không thể khởi tạo quyền Patient.",
                        statusCode: StatusCodes.Status500InternalServerError);
                }
            }

            await using var transaction =
                await db.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    PhoneNumber = phone,
                    FullName = fullName
                };

                var createResult = await userManager.CreateAsync(
                    user,
                    request.Password);

                if (!createResult.Succeeded)
                {
                    return Results.BadRequest(new
                    {
                        message = "Đăng ký không thành công.",
                        errors = createResult.Errors.Select(e => new
                        {
                            e.Code,
                            e.Description
                        })
                    });
                }

                var roleResult = await userManager.AddToRoleAsync(
                    user,
                    "Patient");

                if (!roleResult.Succeeded)
                {
                    return Results.Problem(
                        title: "Không thể gán quyền Patient.",
                        statusCode: StatusCodes.Status500InternalServerError);
                }

                var patient = new Patient
                {
                    FullName = fullName,
                    Phone = phone,
                    UserId = user.Id
                };

                db.Patients.Add(patient);

                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return Results.Created("/auth/register", new
                {
                    message = "Đăng ký tài khoản thành công.",
                    userId = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    role = "Patient"
                });
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);

                return Results.Conflict(new
                {
                    message =
                        "Thông tin đăng ký bị trùng hoặc không thể lưu vào database."
                });
            }
        });

        // ĐĂNG NHẬP
        group.MapPost("/login", async (
            LoginRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration configuration) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email)
                || string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.BadRequest(new
                {
                    message = "Vui lòng nhập email và mật khẩu."
                });
            }

            var email = request.Email.Trim();

            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                return Results.Unauthorized();
            }

            var passwordResult =
                await signInManager.CheckPasswordSignInAsync(
                    user,
                    request.Password,
                    lockoutOnFailure: true);

            if (!passwordResult.Succeeded)
            {
                return Results.Unauthorized();
            }

            var roles = await userManager.GetRolesAsync(user);

            var jwtKey = configuration["Jwt:Key"];
            var jwtIssuer = configuration["Jwt:Issuer"];
            var jwtAudience = configuration["Jwt:Audience"];

            if (string.IsNullOrWhiteSpace(jwtKey)
                || string.IsNullOrWhiteSpace(jwtIssuer)
                || string.IsNullOrWhiteSpace(jwtAudience))
            {
                return Results.Problem(
                    title: "Cấu hình JWT không đầy đủ.",
                    statusCode: StatusCodes.Status500InternalServerError);
            }

            var keyBytes = Convert.FromBase64String(jwtKey);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id),
                new(ClaimTypes.NameIdentifier, user.Id),
                new("name", user.FullName),
                new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
                new(JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString())
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim("role", role));
            }

            var signingKey = new SymmetricSecurityKey(keyBytes);

            var credentials = new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

            var expiresAt = DateTime.UtcNow.AddHours(2);

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials);

            var tokenString =
                new JwtSecurityTokenHandler().WriteToken(token);

            return Results.Ok(new
            {
                accessToken = tokenString,
                tokenType = "Bearer",
                expiresAt,
                user = new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    roles
                }
            });
        });
                // LẤY THÔNG TIN TÀI KHOẢN HIỆN TẠI
        group.MapGet("/me", (ClaimsPrincipal user) =>
        {
            return Results.Ok(new
            {
                userId = user.FindFirstValue(ClaimTypes.NameIdentifier),
                fullName = user.FindFirstValue("name"),
                email = user.FindFirstValue(JwtRegisteredClaimNames.Email),
                roles = user.FindAll("role").Select(c => c.Value)
            });
        })
        .RequireAuthorization();

        return app;
    }
}

// DTO ĐĂNG KÝ
public record RegisterRequest(
    string FullName,
    string Email,
    string Phone,
    string Password);

// DTO ĐĂNG NHẬP
public record LoginRequest(
    string Email,
    string Password);