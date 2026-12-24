using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Pharma_Track.Hubs;

// Server-to-client only: the server pushes events, browsers never call hub methods.
// Only Pharmacists may connect, so every connected client is a Pharmacist.
[Authorize(Roles = "Pharmacist")]
public class PharmacyHub : Hub
{
    private readonly ILogger<PharmacyHub> _log;

    public PharmacyHub(ILogger<PharmacyHub> log)
    {
        _log = log;
    }

    public override Task OnConnectedAsync()
    {
        _log.LogInformation("Live client connected: {User}", Context.User?.Identity?.Name);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _log.LogInformation("Live client disconnected: {User}", Context.User?.Identity?.Name);
        return base.OnDisconnectedAsync(exception);
    }
}