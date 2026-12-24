namespace Pharma_Track.ViewModels.Sales;

public class InvoiceBatchViewModel
{
    public int SaleItemId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int QuantityTaken { get; set; }
}

public class InvoiceLineViewModel
{
    public int SaleItemId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
    public List<InvoiceBatchViewModel> Batches { get; set; } = new();
}

public class InvoiceViewModel
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount => Subtotal - TotalAmount;
    public List<InvoiceLineViewModel> Lines { get; set; } = new();
}
