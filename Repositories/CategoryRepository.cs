using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Repositories;

// GetAll / GetById / Add / Update / Delete are inherited from GenericRepository<Category>
public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
{
    public CategoryRepository(IDbConnectionFactory db) : base(db, "Categories") { }

    protected override string DefaultOrder => "Name";

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        using var conn = _db.Create();
        var count = await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1) FROM Categories
              WHERE Name = @name AND (@excludeId IS NULL OR Id <> @excludeId)",
            new { name, excludeId });
        return count > 0;
    }

    public async Task<bool> IsInUseAsync(int id)
    {
        using var conn = _db.Create();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM Medicines WHERE CategoryId = @id", new { id });
        return count > 0;
    }
}