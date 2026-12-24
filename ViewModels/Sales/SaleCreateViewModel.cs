namespace Pharma_Track.ViewModels.Sales;

public class SaleCreateViewModel
{
    public string? Search { get; set; }
    public List<MedicineOptionViewModel> Results { get; set; } = new();
    public List<CartItem> Cart { get; set; } = new();
    public decimal Subtotal => Cart.Sum(c => c.LineTotal);
    public decimal MaxDiscountPercent { get; set; }
}