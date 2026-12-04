using LiveWire.Web.Data;
using LiveWire.Web.Discord;
using LiveWire.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Endpoints;

public static class DiscordAdminEndpoints
{
    public static IEndpointRouteBuilder MapDiscordAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin/discord")
            .RequireAuthorization(AdminAuthEndpoints.AdminPolicy);

        group.MapGet("/webhook", async (DiscordWebhookStore store, CancellationToken ct) =>
        {
            bool configured = await store.IsConfiguredAsync(ct);
            return Results.Ok(new { configured });
        });

        group.MapPut("/webhook", async (
            [FromBody] SetWebhookRequest request,
            DiscordWebhookStore store,
            CancellationToken ct) =>
        {
            try
            {
                await store.SetWebhookUrlAsync(request.WebhookUrl ?? string.Empty, ct);
            }
            catch (ArgumentException ex)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["webhookUrl"] = new[] { ex.Message }
                });
            }

            return Results.Ok(new { configured = true });
        });

        group.MapPost("/test", (DiscordJobQueue queue) =>
        {
            queue.Enqueue(new DiscordJob(DiscordJobKind.TestEmbed, null));
            return Results.Accepted(value: new { queued = true });
        });

        group.MapPost("/signals/{id:long}/resync", async (
            long id,
            LiveWireDbContext db,
            DiscordJobQueue queue,
            CancellationToken ct) =>
        {
            bool exists = await db.Signals.AnyAsync(x => x.Id == id, ct);
            if (!exists)
            {
                return Results.NotFound();
            }

            queue.Enqueue(new DiscordJob(DiscordJobKind.ResyncSignal, id));
            return Results.Accepted(value: new { queued = true, signalId = id });
        });

        return app;
    }
}

public sealed class SetWebhookRequest
{
    public string? WebhookUrl { get; set; }
}
