using Pharma_Track.Models;

namespace Pharma_Track.Repositories.Interfaces;

public interface ISupplierRepository : IGenericRepository<Supplier>
{
    Task<bool> IsInUseAsync(int id);
}