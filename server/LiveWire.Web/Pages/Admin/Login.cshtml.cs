using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using LiveWire.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace LiveWire.Web.Pages.Admin;

[EnableRateLimiting("admin-login")]
public sealed class LoginModel : PageModel
{
    private readonly AdminOptions _admin;
    private readonly IPasswordHasher<string> _hasher;

    public LoginModel(IOptions<AdminOptions> admin, IPasswordHasher<string> hasher)
    {
        _admin = admin.Value;
        _hasher = hasher;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    public sealed class InputModel
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToPage("/Admin/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(_admin.PasswordHash))
        {
            ErrorMessage = "Admin login is not configured. Set Admin:PasswordHash.";
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        bool userOk = string.Equals(Input.Username.Trim(), _admin.Username, StringComparison.Ordinal);
        var verify = _hasher.VerifyHashedPassword(_admin.Username, _admin.PasswordHash, Input.Password);
        bool passOk = verify is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;

        if (!userOk || !passOk)
        {
            ErrorMessage = "Invalid username or password.";
            return Page();
        }

        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(ClaimTypes.Name, _admin.Username));
        identity.AddClaim(new Claim(ClaimTypes.Role, "Admin"));

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        return RedirectToPage("/Admin/Index");
    }
}
