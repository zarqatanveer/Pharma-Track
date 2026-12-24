namespace Pharma_Track.ViewModels.Purchases;

public class PurchaseListItemViewModel
{
    public int Id { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public int LineCount { get; set; }
    public decimal TotalCost { get; set; }
    public string? RecordedBy { get; set; }
}
