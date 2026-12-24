using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Repositories;

// GetAll / GetById / Add / Update / Delete are inherited from GenericRepository<Supplier>
public class SupplierRepository : GenericRepository<Supplier>, ISupplierRepository
{
    public SupplierRepository(IDbConnectionFactory db) : base(db, "Suppliers") { }

    protected override string DefaultOrder => "Name";

    public async Task<bool> IsInUseAsync(int id)
    {
        using var conn = _db.Create();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM Purchases WHERE SupplierId = @id", new { id });
        return count > 0;
    }
}