namespace Pharma_Track.ViewModels.Purchases;

public class PurchaseDetailsLineViewModel
{
    public string MedicineName { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int QuantityPurchased { get; set; }
    public int QuantityRemaining { get; set; }
    public decimal CostPrice { get; set; }
    public decimal LineTotal => QuantityPurchased * CostPrice;
}

public class PurchaseDetailsViewModel
{
    public int Id { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? RecordedBy { get; set; }
    public decimal TotalCost { get; set; }
    public List<PurchaseDetailsLineViewModel> Lines { get; set; } = new();
}