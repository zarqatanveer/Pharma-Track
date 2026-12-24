using Pharma_Track.ViewModels.Shared;

namespace Pharma_Track.ViewModels.Sales;

public class SaleHistoryItemViewModel
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class SaleHistoryViewModel
{
    public string? Search { get; set; }
    public DateTime? Date { get; set; }
    public PagedList<SaleHistoryItemViewModel> Sales { get; set; } = new();
}
