namespace Pharma_Track.Models;

public class Batch
{
    public int Id { get; set; }
    public int MedicineId { get; set; }
    public int PurchaseId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int QuantityPurchased { get; set; }    
    public int QuantityRemaining { get; set; }     
    public decimal CostPrice { get; set; }
}
