namespace Pharma_Track.ViewModels.Purchases;

// No validation attributes on purpose: the controller validates each line
// and writes clear messages like "Line 2: expiry date is required."
public class PurchaseLineViewModel
{
    public int MedicineId { get; set; }
    public string? BatchNumber { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int Quantity { get; set; }
    public decimal CostPrice { get; set; }
}