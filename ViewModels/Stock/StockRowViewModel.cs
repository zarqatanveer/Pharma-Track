namespace Pharma_Track.ViewModels.Stock;

public class StockRowViewModel
{
    public int BatchId { get; set; }
    public int MedicineId { get; set; }
    public int PurchaseId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int QuantityPurchased { get; set; }
    public int QuantityRemaining { get; set; }
    public decimal CostPrice { get; set; }
    public bool SellsFirst { get; set; }
}