using Microsoft.Extensions.Caching.Memory;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Repositories.Cached;

public class CachedSupplierRepository : ISupplierRepository
{
    private const string AllKey = "suppliers:all";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly ISupplierRepository _inner;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CachedSupplierRepository> _log;

    public CachedSupplierRepository(ISupplierRepository inner, IMemoryCache cache,
                                    ILogger<CachedSupplierRepository> log)
    {
        _inner = inner;
        _cache = cache;
        _log = log;
    }

    public async Task<IEnumerable<Supplier>> GetAllAsync()
    {
        if (_cache.TryGetValue(AllKey, out List<Supplier>? cached) && cached != null)
        {
            _log.LogInformation("Cache HIT {Key}", AllKey);
            return cached;
        }

        _log.LogInformation("Cache MISS {Key}", AllKey);
        var fresh = (await _inner.GetAllAsync()).ToList();
        _cache.Set(AllKey, fresh, Lifetime);
        return fresh;
    }

    public Task<Supplier?> GetByIdAsync(int id) => _inner.GetByIdAsync(id);

    public async Task<int> AddAsync(Supplier supplier)
    {
        var id = await _inner.AddAsync(supplier);
        _cache.Remove(AllKey);
        return id;
    }

    public async Task<bool> UpdateAsync(Supplier supplier)
    {
        var ok = await _inner.UpdateAsync(supplier);
        _cache.Remove(AllKey);
        return ok;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var ok = await _inner.DeleteAsync(id);
        _cache.Remove(AllKey);
        return ok;
    }

    public Task<bool> IsInUseAsync(int id) => _inner.IsInUseAsync(id);
}