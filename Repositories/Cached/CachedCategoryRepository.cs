using Microsoft.Extensions.Caching.Memory;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Repositories.Cached;

// Wraps the real repository. Reads of the category list are cached; any change clears the cache.
public class CachedCategoryRepository : ICategoryRepository
{
    private const string AllKey = "categories:all";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly ICategoryRepository _inner;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CachedCategoryRepository> _log;

    public CachedCategoryRepository(ICategoryRepository inner, IMemoryCache cache,
                                    ILogger<CachedCategoryRepository> log)
    {
        _inner = inner;
        _cache = cache;
        _log = log;
    }

    public async Task<IEnumerable<Category>> GetAllAsync()
    {
        if (_cache.TryGetValue(AllKey, out List<Category>? cached) && cached != null)
        {
            _log.LogInformation("Cache HIT {Key}", AllKey);
            return cached;
        }

        _log.LogInformation("Cache MISS {Key}", AllKey);
        var fresh = (await _inner.GetAllAsync()).ToList();
        _cache.Set(AllKey, fresh, Lifetime);
        return fresh;
    }

    public Task<Category?> GetByIdAsync(int id) => _inner.GetByIdAsync(id);

    public async Task<int> AddAsync(Category category)
    {
        var id = await _inner.AddAsync(category);
        _cache.Remove(AllKey);
        return id;
    }

    public async Task<bool> UpdateAsync(Category category)
    {
        var ok = await _inner.UpdateAsync(category);
        _cache.Remove(AllKey);
        return ok;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var ok = await _inner.DeleteAsync(id);
        _cache.Remove(AllKey);
        return ok;
    }

    public Task<bool> NameExistsAsync(string name, int? excludeId = null) =>
        _inner.NameExistsAsync(name, excludeId);

    public Task<bool> IsInUseAsync(int id) => _inner.IsInUseAsync(id);
}