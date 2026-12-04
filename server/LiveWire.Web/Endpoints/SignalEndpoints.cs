using System.Text.Json;
using LiveWire.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LiveWire.Web.Endpoints;

public static class SignalEndpoints
{
    public static IEndpointRouteBuilder MapSignalEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/signals", HandlePostAsync);
        return app;
    }

    private static async Task<IResult> HandlePostAsync(
        HttpRequest http,
        SignalIngestService ingest,
        IOptions<LiveWireOptions> options,
        CancellationToken cancellationToken)
    {
        string? apiKey = http.Headers["X-Api-Key"].FirstOrDefault();
        if (!ApiKeyValidator.IsValid(apiKey, options.Value.ApiKey))
        {
            return Results.Problem(
                title: "Unauthorized",
                detail: "Missing or invalid X-Api-Key header.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        // Sierra Chart may send a non-JSON Content-Type; still accept a JSON body.
        SignalIngestRequest? body;
        try
        {
            body = await JsonSerializer.DeserializeAsync<SignalIngestRequest>(
                http.Body,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                },
                cancellationToken);
        }
        catch (JsonException)
        {
            return Results.Problem(
                title: "Invalid JSON",
                detail: "Request body must be a JSON object matching the signal contract.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (body is null)
        {
            return Results.Problem(
                title: "Invalid JSON",
                detail: "Request body is required.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        SignalIngestResult result = await ingest.IngestAsync(body, cancellationToken);

        return result.Outcome switch
        {
            SignalIngestOutcome.Created => Results.Created(
                $"/api/v1/signals/{result.Signal!.Id}",
                new
                {
                    id = result.Signal.Id,
                    dedupeKey = result.Signal.DedupeKey,
                    discordStatus = result.Signal.DiscordStatus
                }),
            SignalIngestOutcome.Duplicate => Results.Ok(new { duplicate = true }),
            SignalIngestOutcome.Invalid => Results.ValidationProblem(result.Errors!),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
