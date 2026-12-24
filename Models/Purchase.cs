namespace Pharma_Track.Models;

public class Purchase
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public DateTime PurchaseDate { get; set; }
    public decimal TotalCost { get; set; }
    public string CreatedById { get; set; } = string.Empty;  
}