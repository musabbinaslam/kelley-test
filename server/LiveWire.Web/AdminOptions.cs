namespace LiveWire.Web;

/// <summary>
/// Cookie-auth admin account. Password is stored as ASP.NET Identity PasswordHasher hash.
/// Full Razor admin UI arrives in Phase 4; Phase 3 exposes JSON login for Discord admin APIs.
/// </summary>
public sealed class AdminOptions
{
    public const string SectionName = "Admin";

    public string Username { get; set; } = "admin";

    /// <summary>PasswordHasher&lt;string&gt; hash. Empty means admin login is disabled.</summary>
    public string PasswordHash { get; set; } = string.Empty;
}
