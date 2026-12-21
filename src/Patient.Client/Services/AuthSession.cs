namespace Patient.Client.Services;

public sealed class AuthSession
{
    public string? AccessToken { get; private set; }
    public string? UserId { get; private set; }
    public string? FullName { get; private set; }
    public string? Email { get; private set; }
    public string[] Roles { get; private set; } = [];

    public bool IsAuthenticated =>
        !string.IsNullOrWhiteSpace(AccessToken);

    public event Action? OnChange;

    public void SetSession(
        string accessToken,
        string userId,
        string fullName,
        string email,
        string[] roles)
    {
        AccessToken = accessToken;
        UserId = userId;
        FullName = fullName;
        Email = email;
        Roles = roles ?? [];

        OnChange?.Invoke();
    }

    public void ClearSession()
    {
        AccessToken = null;
        UserId = null;
        FullName = null;
        Email = null;
        Roles = [];

        OnChange?.Invoke();
    }

    public bool HasRole(string role)
    {
        return Roles.Contains(
            role,
            StringComparer.OrdinalIgnoreCase);
    }
}