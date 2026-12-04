using System.Threading.RateLimiting;
using LiveWire.Web;
using LiveWire.Web.Data;
using LiveWire.Web.Discord;
using LiveWire.Web.Endpoints;
using LiveWire.Web.Hubs;
using LiveWire.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<LiveWireOptions>(builder.Configuration.GetSection(LiveWireOptions.SectionName));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<IPasswordHasher<string>, PasswordHasher<string>>();
builder.Services.AddRazorPages();
builder.Services.AddSignalR();
builder.Services.AddAntiforgery();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "LiveWire.Admin";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.LoginPath = "/admin/login";
        options.AccessDeniedPath = "/admin/login";
        options.Events.OnRedirectToLogin = context =>
        {
            if (IsApiRequest(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (IsApiRequest(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AdminAuthEndpoints.AdminPolicy, policy =>
        policy.RequireAuthenticatedUser().RequireRole("Admin"));
});

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("admin-login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

builder.Services.AddDbContext<LiveWireDbContext>((sp, options) =>
{
    var liveWire = sp.GetRequiredService<IOptions<LiveWireOptions>>().Value;
    var env = sp.GetRequiredService<IHostEnvironment>();
    string cs = NormalizeSqliteConnectionString(liveWire.ConnectionString, env.ContentRootPath);
    options.UseSqlite(cs);
});

builder.Services.AddScoped<SignalIngestService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<ConfigService>();
builder.Services.AddScoped<DiscordWebhookStore>();
builder.Services.AddSingleton<DiscordJobQueue>();
builder.Services.AddHttpClient<IDiscordWebhookClient, DiscordWebhookClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHostedService<DiscordSenderService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        await next();
    });
}

app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var liveWire = scope.ServiceProvider.GetRequiredService<IOptions<LiveWireOptions>>().Value;
    string cs = NormalizeSqliteConnectionString(liveWire.ConnectionString, app.Environment.ContentRootPath);
    EnsureSqliteDirectory(cs);

    var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
    db.Database.Migrate();
    await ConfigSeeder.EnsureDefaultsAsync(db);
}

app.MapRazorPages();
app.MapHub<SignalsHub>("/hubs/signals");
app.MapSignalEndpoints();
app.MapDashboardEndpoints();
app.MapAdminAuthEndpoints();
app.MapAdminConfigEndpoints();
app.MapDiscordAdminEndpoints();

app.Run();

static bool IsApiRequest(HttpRequest request) =>
    request.Path.StartsWithSegments("/api")
    || string.Equals(request.Headers.Accept.ToString(), "application/json", StringComparison.OrdinalIgnoreCase);

static string NormalizeSqliteConnectionString(string connectionString, string contentRoot)
{
    const string prefix = "Data Source=";
    int idx = connectionString.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
    if (idx < 0)
    {
        return connectionString;
    }

    string path = connectionString[(idx + prefix.Length)..].Trim().Trim('"');
    if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path))
    {
        return connectionString;
    }

    string absolute = Path.GetFullPath(Path.Combine(contentRoot, path));
    return prefix + absolute;
}

static void EnsureSqliteDirectory(string connectionString)
{
    const string prefix = "Data Source=";
    int idx = connectionString.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
    if (idx < 0)
    {
        return;
    }

    string path = connectionString[(idx + prefix.Length)..].Trim().Trim('"');
    string? dir = Path.GetDirectoryName(path);
    if (!string.IsNullOrEmpty(dir))
    {
        Directory.CreateDirectory(dir);
    }
}

public partial class Program
{
}
