namespace Pharma_Track.ViewModels.Live;

public class LowStockLine
{
    public string Name { get; set; } = string.Empty;
    public int Stock { get; set; }
    public int ReorderLevel { get; set; }
}

// The message pushed to Pharmacists after a sale
public class LiveUpdate
{
    public string Invoice { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Cashier { get; set; } = string.Empty;

    public int TodayCount { get; set; }
    public decimal TodayTotal { get; set; }

    public int LowStockCount { get; set; }
    public int ExpiringSoonCount { get; set; }
    public int ExpiredCount { get; set; }
    public bool HasUrgent { get; set; }

    // Medicines in this sale that are now at or below their reorder level
    public List<LowStockLine> LowStock { get; set; } = new();
}