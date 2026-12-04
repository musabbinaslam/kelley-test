var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Phase 0 stub: prove the host boots. Real API routes start in Phase 2.
app.MapGet("/", () => Results.Text("LiveWire EMA — Phase 0 scaffold"));

app.Run();

// Expose Program to WebApplicationFactory in LiveWire.Web.Tests.
public partial class Program
{
}
