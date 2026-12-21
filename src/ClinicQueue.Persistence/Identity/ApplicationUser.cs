using Microsoft.AspNetCore.Identity;

namespace ClinicQueue.Persistence.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
