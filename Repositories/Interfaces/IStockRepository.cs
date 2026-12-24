using Pharma_Track.ViewModels.Shared;
using Pharma_Track.ViewModels.Stock;

namespace Pharma_Track.Repositories.Interfaces;

public interface IStockRepository
{
    Task<PagedList<StockRowViewModel>> GetPagedAsync(string? search, string status, int page, int pageSize);
    Task<StockSummaryViewModel> GetSummaryAsync();
}