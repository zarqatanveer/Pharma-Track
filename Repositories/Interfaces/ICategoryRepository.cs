using Pharma_Track.Models;

namespace Pharma_Track.Repositories.Interfaces;

public interface ICategoryRepository : IGenericRepository<Category>
{
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
    Task<bool> IsInUseAsync(int id);
}