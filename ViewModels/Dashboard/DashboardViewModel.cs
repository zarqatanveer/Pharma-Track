using Pharma_Track.ViewModels.Alerts;

namespace Pharma_Track.ViewModels.Dashboard;

public class DashboardSummary
{
    public int TodaySalesCount { get; set; }
    public decimal TodaySalesTotal { get; set; }
    public int TotalMedicines { get; set; }
}

public class DashboardViewModel
{
    public DashboardSummary Summary { get; set; } = new();
    public AlertsViewModel Alerts { get; set; } = new();

    public int LowStockCount => Alerts.LowStock.Count;
    public int ExpiringSoonCount => Alerts.ExpiringSoon.Count;
    public int ExpiredCount => Alerts.Expired.Count;
}