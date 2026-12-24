using Microsoft.AspNetCore.SignalR;
using Pharma_Track.Hubs;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Live;

namespace Pharma_Track.Services;

public class LiveUpdateService : ILiveUpdateService
{
    private readonly IHubContext<PharmacyHub> _hub;
    private readonly ISaleRepository _sales;
    private readonly IDashboardRepository _dashboard;
    private readonly IAlertRepository _alerts;
    private readonly ILogger<LiveUpdateService> _log;

    public LiveUpdateService(IHubContext<PharmacyHub> hub, ISaleRepository sales,
                             IDashboardRepository dashboard, IAlertRepository alerts,
                             ILogger<LiveUpdateService> log)
    {
        _hub = hub;
        _sales = sales;
        _dashboard = dashboard;
        _alerts = alerts;
        _log = log;
    }

    public async Task SaleCompletedAsync(int saleId, IReadOnlyCollection<int> soldMedicineIds)
    {
        // A problem here must never undo or hide a sale that is already saved
        try
        {
            var invoice = await _sales.GetInvoiceAsync(saleId);
            if (invoice == null) return;

            var summary = await _dashboard.GetSummaryAsync();
            var alerts = await _alerts.GetAlertsAsync();

            var update = new LiveUpdate
            {
                Invoice = invoice.InvoiceNumber,
                Total = invoice.TotalAmount,
                Cashier = invoice.CashierName,
                TodayCount = summary.TodaySalesCount,
                TodayTotal = summary.TodaySalesTotal,
                LowStockCount = alerts.LowStock.Count,
                ExpiringSoonCount = alerts.ExpiringSoon.Count,
                ExpiredCount = alerts.Expired.Count,
                HasUrgent = alerts.Expired.Any() || alerts.ExpiringSoon.Any(b => b.DaysLeft <= 30),
                LowStock = alerts.LowStock
                    .Where(m => soldMedicineIds.Contains(m.MedicineId))
                    .Select(m => new LowStockLine { Name = m.Name, Stock = m.Stock, ReorderLevel = m.ReorderLevel })
                    .ToList()
            };

            await _hub.Clients.All.SendAsync("saleCompleted", update);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Could not send the live update for sale {SaleId}", saleId);
        }
    }
}
