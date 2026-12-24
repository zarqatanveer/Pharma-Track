using Pharma_Track.ViewModels.Sales;
using Pharma_Track.ViewModels.Shared;

namespace Pharma_Track.Repositories.Interfaces;

public interface ISaleRepository
{
    Task<List<MedicineOptionViewModel>> SearchSellableAsync(string? term);
    Task<MedicineOptionViewModel?> GetSellableAsync(int medicineId);
    Task<int> GetAvailableStockAsync(int medicineId);

    Task<SaleResult> CompleteSaleAsync(
        string cashierId,
        IEnumerable<SaleLine> lines,
        decimal discountPercent);

    Task<InvoiceViewModel?> GetInvoiceAsync(int saleId);

    Task<PagedList<SaleHistoryItemViewModel>> GetHistoryAsync(
        string? search, DateTime? date, int page, int pageSize);
}