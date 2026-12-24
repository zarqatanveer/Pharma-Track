using Microsoft.Extensions.Caching.Memory;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Medicines;
using Pharma_Track.ViewModels.Shared;
using Pharma_Track.Data;
namespace Pharma_Track.Repositories.Cached;

public class CachedMedicineRepository : IMedicineRepository
{
    private const string OptionsKey = "medicines:options";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly IMedicineRepository _inner;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CachedMedicineRepository> _log;

    public CachedMedicineRepository(IMedicineRepository inner, IMemoryCache cache,
                                    ILogger<CachedMedicineRepository> log)
    {
        _inner = inner;
        _cache = cache;
        _log = log;
    }

    // ---- cached: the dropdown list (active medicines only) ----
    public async Task<IEnumerable<LookupItem>> GetOptionsAsync()
    {
        if (_cache.TryGetValue(OptionsKey, out List<LookupItem>? cached) && cached != null)
        {
            _log.LogInformation("Cache HIT {Key}", OptionsKey);
            return cached;
        }

        _log.LogInformation("Cache MISS {Key}", OptionsKey);
        var fresh = (await _inner.GetOptionsAsync()).ToList();
        _cache.Set(OptionsKey, fresh, Lifetime);
        return fresh;
    }

    // ---- changes that affect the dropdown clear the cache ----
    public async Task<int> AddAsync(Medicine m)
    {
        var id = await _inner.AddAsync(m);
        _cache.Remove(OptionsKey);
        _cache.Remove(CacheKeys.AlertCount);
        return id;
    }

    public async Task<bool> UpdateAsync(Medicine m)
    {
        var ok = await _inner.UpdateAsync(m);
        _cache.Remove(OptionsKey);
        _cache.Remove(CacheKeys.AlertCount);
        return ok;
    }

    public async Task<bool> SetActiveAsync(int id, bool isActive)
    {
        var ok = await _inner.SetActiveAsync(id, isActive);
        _cache.Remove(OptionsKey);
        _cache.Remove(CacheKeys.AlertCount);
        return ok;
    }

    // ---- everything else goes straight to the real repository ----
    public Task<PagedList<MedicineListItemViewModel>> GetPagedAsync(
        string? search, int? categoryId, bool showInactive, int page, int pageSize) =>
        _inner.GetPagedAsync(search, categoryId, showInactive, page, pageSize);

    public Task<IEnumerable<Medicine>> GetAllAsync() => _inner.GetAllAsync();

    public Task<Medicine?> GetByIdAsync(int id) => _inner.GetByIdAsync(id);

    public Task<bool> DeleteAsync(int id) => _inner.DeleteAsync(id);   // throws: medicines are never deleted

    public Task<bool> ExistsAsync(string name, string dosageForm, string? strength, int? excludeId = null) =>
        _inner.ExistsAsync(name, dosageForm, strength, excludeId);
}
