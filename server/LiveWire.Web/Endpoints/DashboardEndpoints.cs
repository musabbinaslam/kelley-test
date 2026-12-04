using LiveWire.Web.Services;
using Microsoft.Extensions.Options;

namespace LiveWire.Web.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/dashboard", async (DashboardService dashboard, CancellationToken ct) =>
            Results.Ok(await dashboard.GetDashboardAsync(cancellationToken: ct)));

        app.MapGet("/api/v1/config/ninjatrader", async (
            HttpRequest http,
            ConfigService configs,
            IOptions<LiveWireOptions> options,
            CancellationToken ct) =>
        {
            string? apiKey = http.Headers["X-Api-Key"].FirstOrDefault();
            if (!ApiKeyValidator.IsValid(apiKey, options.Value.ApiKey))
            {
                return Results.Problem(
                    title: "Unauthorized",
                    detail: "Missing or invalid X-Api-Key header.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            return Results.Ok(await configs.GetNinjaTraderPublicAsync(ct));
        });

        return app;
    }
}
