using Pharma_Track.Models;
using Pharma_Track.ViewModels.Medicines;
using Pharma_Track.ViewModels.Shared;

namespace Pharma_Track.Repositories.Interfaces;

public interface IMedicineRepository : IGenericRepository<Medicine>
{
    Task<PagedList<MedicineListItemViewModel>> GetPagedAsync(
        string? search, int? categoryId, bool showInactive, int page, int pageSize);

    Task<bool> SetActiveAsync(int id, bool isActive);

    Task<bool> ExistsAsync(string name, string dosageForm, string? strength, int? excludeId = null);

    Task<IEnumerable<LookupItem>> GetOptionsAsync();
}