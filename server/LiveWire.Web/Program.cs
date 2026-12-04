using LiveWire.Web;
using LiveWire.Web.Data;
using LiveWire.Web.Endpoints;
using LiveWire.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<LiveWireOptions>(builder.Configuration.GetSection(LiveWireOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();

// Resolve the connection string from options at context creation time so
// WebApplicationFactory / env overrides are honoured (do not capture at startup).
builder.Services.AddDbContext<LiveWireDbContext>((sp, options) =>
{
    var liveWire = sp.GetRequiredService<IOptions<LiveWireOptions>>().Value;
    var env = sp.GetRequiredService<IHostEnvironment>();
    string cs = NormalizeSqliteConnectionString(liveWire.ConnectionString, env.ContentRootPath);
    options.UseSqlite(cs);
});

builder.Services.AddScoped<SignalIngestService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

using (var scope = app.Services.CreateScope())
{
    var liveWire = scope.ServiceProvider.GetRequiredService<IOptions<LiveWireOptions>>().Value;
    string cs = NormalizeSqliteConnectionString(liveWire.ConnectionString, app.Environment.ContentRootPath);
    EnsureSqliteDirectory(cs);

    var db = scope.ServiceProvider.GetRequiredService<LiveWireDbContext>();
    db.Database.Migrate();
    await ConfigSeeder.EnsureDefaultsAsync(db);
}

app.MapGet("/", () => Results.Text("LiveWire EMA API"));
app.MapSignalEndpoints();

app.Run();

static string NormalizeSqliteConnectionString(string connectionString, string contentRoot)
{
    // Relative Data Source paths are resolved against content root (not process cwd),
    // so `Data/livewire.db` is stable for `dotnet run` and tests can still pass absolute paths.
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

// Expose Program to WebApplicationFactory in LiveWire.Web.Tests.
public partial class Program
{
}
