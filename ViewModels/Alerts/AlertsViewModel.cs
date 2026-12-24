namespace Pharma_Track.ViewModels.Alerts;

public class LowStockAlertItem
{
    public int MedicineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Stock { get; set; }
    public int ReorderLevel { get; set; }
}

public class BatchAlertItem
{
    public int BatchId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int QuantityRemaining { get; set; }
    public int DaysLeft => (ExpiryDate.Date - DateTime.Today).Days;
}

public class AlertsViewModel
{
    public List<LowStockAlertItem> LowStock { get; set; } = new();
    public List<BatchAlertItem> ExpiringSoon { get; set; } = new();   // 0 to 60 days
    public List<BatchAlertItem> Expired { get; set; } = new();
}
