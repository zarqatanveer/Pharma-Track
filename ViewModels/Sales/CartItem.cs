namespace Pharma_Track.ViewModels.Sales;

public class CartItem
{
    public int MedicineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}