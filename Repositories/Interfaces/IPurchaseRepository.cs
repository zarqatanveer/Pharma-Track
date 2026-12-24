using Pharma_Track.Models;
using Pharma_Track.ViewModels.Purchases;
using Pharma_Track.ViewModels.Shared;

namespace Pharma_Track.Repositories.Interfaces;

public interface IPurchaseRepository
{
    Task<PagedList<PurchaseListItemViewModel>> GetPagedAsync(int page, int pageSize);
    Task<PurchaseDetailsViewModel?> GetDetailsAsync(int id);
    Task<int> CreateAsync(Purchase purchase, IReadOnlyList<Batch> batches);
    Task<bool> BatchExistsAsync(int medicineId, string batchNumber);
}
