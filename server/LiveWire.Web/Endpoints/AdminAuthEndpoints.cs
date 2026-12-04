using System.Security.Claims;
using LiveWire.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace LiveWire.Web.Endpoints;

public static class AdminAuthEndpoints
{
    public const string AdminPolicy = "AdminOnly";

    public static IEndpointRouteBuilder MapAdminAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting("admin-login");

        group.MapPost("/logout", (Delegate)LogoutAsync)
            .RequireAuthorization(AdminPolicy);

        return app;
    }

    private static async Task<IResult> LoginAsync(
        [FromBody] AdminLoginRequest request,
        HttpContext http,
        IOptions<AdminOptions> options,
        IPasswordHasher<string> hasher)
    {
        AdminOptions admin = options.Value;
        if (string.IsNullOrWhiteSpace(admin.PasswordHash))
        {
            return Results.Problem(
                title: "Admin login disabled",
                detail: "Set Admin:PasswordHash via user-secrets or environment variables.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        string username = request.Username?.Trim() ?? string.Empty;
        string password = request.Password ?? string.Empty;

        bool userOk = string.Equals(username, admin.Username, StringComparison.Ordinal);
        var verify = hasher.VerifyHashedPassword(admin.Username, admin.PasswordHash, password);
        bool passOk = verify == PasswordVerificationResult.Success
                      || verify == PasswordVerificationResult.SuccessRehashNeeded;

        if (!userOk || !passOk)
        {
            return Results.Problem(
                title: "Unauthorized",
                detail: "Invalid username or password.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(ClaimTypes.Name, admin.Username));
        identity.AddClaim(new Claim(ClaimTypes.Role, "Admin"));
        var principal = new ClaimsPrincipal(identity);

        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        return Results.Ok(new { authenticated = true, username = admin.Username });
    }

    private static async Task<IResult> LogoutAsync(HttpContext http)
    {
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Ok(new { authenticated = false });
    }
}

public sealed class AdminLoginRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
}
