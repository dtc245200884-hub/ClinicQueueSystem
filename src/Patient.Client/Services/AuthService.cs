
using System.Net.Http.Json;

namespace Patient.Client.Services;

public sealed class AuthService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AuthSession _session;

    public AuthService(
        IHttpClientFactory httpClientFactory,
        AuthSession session)
    {
        _httpClientFactory = httpClientFactory;
        _session = session;
    }

    public async Task<AuthResult> LoginAsync(
        string email,
        string password)
    {
        var client = _httpClientFactory
            .CreateClient("ClinicQueueAPI");

        var response = await client.PostAsJsonAsync(
            "auth/login",
            new LoginRequest(email, password));

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();

            return AuthResult.Failed(
                $"Đăng nhập thất bại (HTTP {(int)response.StatusCode}). {error}");
        }

        var result = await response.Content
            .ReadFromJsonAsync<LoginResponse>();

        if (result is null ||
            string.IsNullOrWhiteSpace(result.AccessToken) ||
            result.User is null)
        {
            return AuthResult.Failed(
                "API không trả về dữ liệu tài khoản hợp lệ.");
        }

        _session.SetSession(
            result.AccessToken,
            result.User.Id,
            result.User.FullName,
            result.User.Email,
            result.User.Roles ?? []);

        return AuthResult.Success();
    }

    public async Task<AuthResult> RegisterAsync(
        string fullName,
        string email,
        string phone,
        string password)
    {
        var client = _httpClientFactory
            .CreateClient("ClinicQueueAPI");

        var response = await client.PostAsJsonAsync(
            "auth/register",
            new RegisterRequest(
                fullName,
                email,
                phone,
                password));

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();

            return AuthResult.Failed(
                string.IsNullOrWhiteSpace(error)
                    ? "Đăng ký không thành công."
                    : error);
        }

        return AuthResult.Success(
            "Đăng ký tài khoản thành công.");
    }

    public void Logout()
    {
        _session.ClearSession();
    }

    private sealed record LoginRequest(
        string Email,
        string Password);

    private sealed record RegisterRequest(
        string FullName,
        string Email,
        string Phone,
        string Password);

    private sealed class LoginResponse
    {
        public string AccessToken { get; set; } = "";
        public LoginUser? User { get; set; }
    }

    private sealed class LoginUser
    {
        public string Id { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string[]? Roles { get; set; }
    }
}

public sealed record AuthResult(
    bool Succeeded,
    string Message)
{
    public static AuthResult Success(
        string message = "Thành công.")
        => new(true, message);

    public static AuthResult Failed(string message)
        => new(false, message);
}
