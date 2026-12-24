using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Pharma_Track.Data;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Alerts;

namespace Pharma_Track.ViewComponents;

public class AlertCountViewComponent : ViewComponent
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);

    private readonly IAlertRepository _alerts;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AlertCountViewComponent> _log;

    public AlertCountViewComponent(IAlertRepository alerts, IMemoryCache cache,
                                   ILogger<AlertCountViewComponent> log)
    {
        _alerts = alerts;
        _cache = cache;
        _log = log;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (_cache.TryGetValue(CacheKeys.AlertCount, out AlertCountViewModel? vm) && vm != null)
        {
            _log.LogInformation("Cache HIT {Key}", CacheKeys.AlertCount);
            return View(vm);
        }

        _log.LogInformation("Cache MISS {Key}", CacheKeys.AlertCount);

        var a = await _alerts.GetAlertsAsync();
        vm = new AlertCountViewModel
        {
            Total = a.LowStock.Count + a.ExpiringSoon.Count + a.Expired.Count,
            HasUrgent = a.Expired.Any() || a.ExpiringSoon.Any(b => b.DaysLeft <= 30)
        };

        // Expires after 30 seconds, and is also removed early whenever stock or medicines change
        _cache.Set(CacheKeys.AlertCount, vm, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = Lifetime
        });

        return View(vm);
    }
}