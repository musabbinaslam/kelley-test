using System.Text.Json;
using LiveWire.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LiveWire.Web.Endpoints;

public static class AdminConfigEndpoints
{
    public static IEndpointRouteBuilder MapAdminConfigEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin/config")
            .RequireAuthorization(AdminAuthEndpoints.AdminPolicy);

        group.MapGet("/{name}", async (string name, ConfigService configs, CancellationToken ct) =>
        {
            var entry = await configs.GetAsync(name, ct);
            if (entry is null)
            {
                return Results.NotFound();
            }

            object? json = null;
            try
            {
                json = JsonSerializer.Deserialize<JsonElement>(entry.JsonValue);
            }
            catch (JsonException)
            {
                json = entry.JsonValue;
            }

            return Results.Ok(new
            {
                key = entry.Key,
                version = entry.Version,
                updatedAtUtc = entry.UpdatedAtUtc,
                config = json
            });
        });

        group.MapPut("/{name}", async (
            string name,
            HttpRequest request,
            ConfigService configs,
            CancellationToken ct) =>
        {
            using var reader = new StreamReader(request.Body);
            string body = await reader.ReadToEndAsync(ct);

            // Accept either raw config JSON or { "config": { ... } } / { "jsonValue": "..." }.
            string jsonValue = body;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("jsonValue", out var jv)
                    && jv.ValueKind == JsonValueKind.String)
                {
                    jsonValue = jv.GetString() ?? body;
                }
                else if (doc.RootElement.TryGetProperty("config", out var cfg))
                {
                    jsonValue = cfg.GetRawText();
                }
            }
            catch (JsonException)
            {
                // use raw body
            }

            var (entry, errors) = await configs.SaveAsync(name, jsonValue, ct);
            if (errors is not null)
            {
                return Results.ValidationProblem(errors);
            }

            if (entry is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(new
            {
                key = entry.Key,
                version = entry.Version,
                updatedAtUtc = entry.UpdatedAtUtc
            });
        });

        return app;
    }
}
