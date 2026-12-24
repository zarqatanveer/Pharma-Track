using Pharma_Track.ViewModels.Shared;

namespace Pharma_Track.ViewModels.Stock;

public class StockIndexViewModel
{
    public PagedList<StockRowViewModel> Rows { get; set; } = new();
    public string? Search { get; set; }
    public string Status { get; set; } = "available";
    public StockSummaryViewModel Summary { get; set; } = new();
}