using Microsoft.AspNetCore.SignalR;

namespace LiveWire.Web.Hubs;

/// <summary>
/// Public live updates for the dashboard.
/// Events: signalReceived, statusUpdated, dashboardConfigChanged.
/// </summary>
public sealed class SignalsHub : Hub
{
}
