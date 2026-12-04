using System.Text.Json;
using LiveWire.Web.Data;
using LiveWire.Web.Discord;
using LiveWire.Web.Endpoints;
using LiveWire.Web.Models;
using LiveWire.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LiveWire.Web.Pages.Admin;

[Authorize(Policy = AdminAuthEndpoints.AdminPolicy)]
public sealed class IndexModel : PageModel
{
    private readonly LiveWireDbContext _db;
    private readonly ConfigService _configs;
    private readonly DiscordWebhookStore _webhooks;
    private readonly DiscordJobQueue _discordQueue;

    public IndexModel(
        LiveWireDbContext db,
        ConfigService configs,
        DiscordWebhookStore webhooks,
        DiscordJobQueue discordQueue)
    {
        _db = db;
        _configs = configs;
        _webhooks = webhooks;
        _discordQueue = discordQueue;
    }

    public string? Flash { get; set; }
    public bool FlashError { get; set; }
    public bool WebhookConfigured { get; set; }
    public List<Signal> RecentSignals { get; set; } = new();

    [BindProperty] public DashboardForm Dashboard { get; set; } = new();
    [BindProperty] public NinjaForm Ninja { get; set; } = new();
    [BindProperty] public DiscordForm Discord { get; set; } = new();
    [BindProperty] public string? WebhookUrl { get; set; }

    public sealed class DashboardForm
    {
        public string Title { get; set; } = "LiveWire EMA";
        public string BullishColor { get; set; } = "#00C853";
        public string BearishColor { get; set; } = "#D50000";
        public bool ShowEma { get; set; } = true;
        public bool ShowHistory { get; set; } = true;
    }

    public sealed class NinjaForm
    {
        public string Ema20Color { get; set; } = "#1E90FF";
        public string Ema50Color { get; set; } = "#FF8C00";
        public int LineThickness { get; set; } = 2;
        public string BullishArrowColor { get; set; } = "#00C853";
        public string BearishArrowColor { get; set; } = "#D50000";
        public bool ShowArrows { get; set; } = true;
        public int PollSeconds { get; set; } = 30;
    }

    public sealed class DiscordForm
    {
        public bool Enabled { get; set; } = true;
        public string Title { get; set; } = "EMA Crossover";
        public string Description { get; set; } = string.Empty;
        public string BullishColor { get; set; } = "#00C853";
        public string BearishColor { get; set; } = "#D50000";
        public string FooterText { get; set; } = "LiveWire";
        public bool FieldPlatform { get; set; } = true;
        public bool FieldSymbol { get; set; } = true;
        public bool FieldTimeframe { get; set; } = true;
        public bool FieldPrice { get; set; } = true;
        public bool FieldEma20 { get; set; } = true;
        public bool FieldEma50 { get; set; } = true;
        public bool FieldTime { get; set; } = true;
    }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostSaveDashboardAsync(CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(new
        {
            title = Dashboard.Title,
            bullishColor = Dashboard.BullishColor,
            bearishColor = Dashboard.BearishColor,
            showEma = Dashboard.ShowEma,
            showHistory = Dashboard.ShowHistory
        });

        var (entry, errors) = await _configs.SaveAsync("dashboard", json, cancellationToken);
        SetFlash(errors is null ? $"Website config saved (v{entry!.Version})." : "Website config invalid.", errors is not null);
        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveNinjaAsync(CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(new
        {
            ema20Color = Ninja.Ema20Color,
            ema50Color = Ninja.Ema50Color,
            lineThickness = Ninja.LineThickness,
            bullishArrowColor = Ninja.BullishArrowColor,
            bearishArrowColor = Ninja.BearishArrowColor,
            showArrows = Ninja.ShowArrows,
            pollSeconds = Ninja.PollSeconds,
            version = 1
        });

        var (entry, errors) = await _configs.SaveAsync("ninjatrader", json, cancellationToken);
        SetFlash(errors is null ? $"NinjaTrader config saved (v{entry!.Version})." : "NinjaTrader config invalid.", errors is not null);
        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveDiscordAsync(CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(new
        {
            enabled = Discord.Enabled,
            title = Discord.Title,
            description = Discord.Description,
            bullishColor = Discord.BullishColor,
            bearishColor = Discord.BearishColor,
            footerText = Discord.FooterText,
            fields = new
            {
                platform = Discord.FieldPlatform,
                symbol = Discord.FieldSymbol,
                timeframe = Discord.FieldTimeframe,
                price = Discord.FieldPrice,
                ema20 = Discord.FieldEma20,
                ema50 = Discord.FieldEma50,
                time = Discord.FieldTime
            }
        });

        var (entry, errors) = await _configs.SaveAsync("discord", json, cancellationToken);
        SetFlash(errors is null ? $"Discord embed config saved (v{entry!.Version})." : "Discord config invalid.", errors is not null);
        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveWebhookAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _webhooks.SetWebhookUrlAsync(WebhookUrl ?? string.Empty, cancellationToken);
            SetFlash("Discord webhook saved.", false);
        }
        catch (ArgumentException ex)
        {
            SetFlash(ex.Message, true);
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostTestDiscordAsync(CancellationToken cancellationToken)
    {
        _discordQueue.Enqueue(new DiscordJob(DiscordJobKind.TestEmbed, null));
        SetFlash("Test Discord embed queued.", false);
        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostResyncAsync(long id, CancellationToken cancellationToken)
    {
        bool exists = await _db.Signals.AnyAsync(x => x.Id == id, cancellationToken);
        if (!exists)
        {
            SetFlash("Signal not found.", true);
        }
        else
        {
            _discordQueue.Enqueue(new DiscordJob(DiscordJobKind.ResyncSignal, id));
            SetFlash($"Resync queued for signal {id}.", false);
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Admin/Login");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        WebhookConfigured = await _webhooks.IsConfiguredAsync(cancellationToken);
        RecentSignals = await _db.Signals.AsNoTracking()
            .OrderByDescending(x => x.ReceivedAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        await BindDashboardAsync(cancellationToken);
        await BindNinjaAsync(cancellationToken);
        await BindDiscordAsync(cancellationToken);
    }

    private async Task BindDashboardAsync(CancellationToken cancellationToken)
    {
        var entry = await _configs.GetAsync("dashboard", cancellationToken);
        if (entry is null) return;
        try
        {
            using var doc = JsonDocument.Parse(entry.JsonValue);
            var root = doc.RootElement;
            Dashboard.Title = root.TryGetProperty("title", out var t) ? t.GetString() ?? Dashboard.Title : Dashboard.Title;
            Dashboard.BullishColor = root.TryGetProperty("bullishColor", out var b) ? b.GetString() ?? Dashboard.BullishColor : Dashboard.BullishColor;
            Dashboard.BearishColor = root.TryGetProperty("bearishColor", out var r) ? r.GetString() ?? Dashboard.BearishColor : Dashboard.BearishColor;
            Dashboard.ShowEma = !root.TryGetProperty("showEma", out var se) || se.GetBoolean();
            Dashboard.ShowHistory = !root.TryGetProperty("showHistory", out var sh) || sh.GetBoolean();
        }
        catch (JsonException)
        {
            // keep defaults
        }
    }

    private async Task BindNinjaAsync(CancellationToken cancellationToken)
    {
        var entry = await _configs.GetAsync("ninjatrader", cancellationToken);
        if (entry is null) return;
        try
        {
            using var doc = JsonDocument.Parse(entry.JsonValue);
            var root = doc.RootElement;
            Ninja.Ema20Color = GetString(root, "ema20Color", Ninja.Ema20Color);
            Ninja.Ema50Color = GetString(root, "ema50Color", Ninja.Ema50Color);
            Ninja.BullishArrowColor = GetString(root, "bullishArrowColor", Ninja.BullishArrowColor);
            Ninja.BearishArrowColor = GetString(root, "bearishArrowColor", Ninja.BearishArrowColor);
            if (root.TryGetProperty("lineThickness", out var lt) && lt.TryGetInt32(out int thickness))
            {
                Ninja.LineThickness = thickness;
            }

            if (root.TryGetProperty("pollSeconds", out var ps) && ps.TryGetInt32(out int poll))
            {
                Ninja.PollSeconds = poll;
            }

            Ninja.ShowArrows = !root.TryGetProperty("showArrows", out var sa) || sa.GetBoolean();
        }
        catch (JsonException)
        {
            // keep defaults
        }
    }

    private async Task BindDiscordAsync(CancellationToken cancellationToken)
    {
        var entry = await _configs.GetAsync("discord", cancellationToken);
        if (entry is null) return;
        var cfg = DiscordEmbedBuilder.ParseOrDefault(entry.JsonValue);
        Discord.Enabled = cfg.Enabled;
        Discord.Title = cfg.Title;
        Discord.Description = cfg.Description;
        Discord.BullishColor = cfg.BullishColor;
        Discord.BearishColor = cfg.BearishColor;
        Discord.FooterText = cfg.FooterText;
        Discord.FieldPlatform = cfg.Fields.Platform;
        Discord.FieldSymbol = cfg.Fields.Symbol;
        Discord.FieldTimeframe = cfg.Fields.Timeframe;
        Discord.FieldPrice = cfg.Fields.Price;
        Discord.FieldEma20 = cfg.Fields.Ema20;
        Discord.FieldEma50 = cfg.Fields.Ema50;
        Discord.FieldTime = cfg.Fields.Time;
    }

    private void SetFlash(string message, bool error)
    {
        Flash = message;
        FlashError = error;
    }

    private static string GetString(JsonElement root, string name, string fallback) =>
        root.TryGetProperty(name, out var p) ? p.GetString() ?? fallback : fallback;
}
