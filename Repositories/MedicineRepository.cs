using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Medicines;
using Pharma_Track.ViewModels.Shared;

namespace Pharma_Track.Repositories;

// GetAll / GetById are inherited. Add and Update are overridden on purpose (see comments).
public class MedicineRepository : GenericRepository<Medicine>, IMedicineRepository
{
    public MedicineRepository(IDbConnectionFactory db) : base(db, "Medicines") { }

    protected override string DefaultOrder => "Name, Strength";

    public async Task<PagedList<MedicineListItemViewModel>> GetPagedAsync(
        string? search, int? categoryId, bool showInactive, int page, int pageSize)
    {
        using var conn = _db.Create();

        // Escape LIKE wildcards so a user typing % or _ searches for those characters
        string? pattern = null;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim()
                .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
            pattern = $"%{s}%";
        }

        const string where = @"
            WHERE (m.IsActive = 1 OR @showInactive = 1)
              AND (@categoryId IS NULL OR m.CategoryId = @categoryId)
              AND (@pattern IS NULL OR m.Name LIKE @pattern ESCAPE '\'
                                    OR m.GenericName LIKE @pattern ESCAPE '\')";

        var filters = new { showInactive = showInactive ? 1 : 0, categoryId, pattern };

        var total = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Medicines m {where}", filters);

        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = (await conn.QueryAsync<MedicineListItemViewModel>($@"
            SELECT m.Id, m.Name, m.GenericName, c.Name AS CategoryName, m.DosageForm, m.Strength,
                   m.SellingPrice, m.ReorderLevel, m.IsActive,
                   ISNULL((SELECT SUM(b.QuantityRemaining) FROM Batches b
                           WHERE b.MedicineId = m.Id
                             AND b.ExpiryDate >= CAST(GETDATE() AS DATE)), 0) AS Stock
            FROM Medicines m
            JOIN Categories c ON c.Id = m.CategoryId
            {where}
            ORDER BY m.Name, m.Strength
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY",
            new
            {
                filters.showInactive,
                filters.categoryId,
                filters.pattern,
                offset = (page - 1) * pageSize,
                pageSize
            })).ToList();

        return new PagedList<MedicineListItemViewModel>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    // Overridden: IsActive is left out of the INSERT on purpose, so new medicines
    // get the table default (active) instead of the C# default (false).
    public override async Task<int> AddAsync(Medicine m)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO Medicines (Name, GenericName, CategoryId, DosageForm, Strength, SellingPrice, ReorderLevel)
              VALUES (@Name, @GenericName, @CategoryId, @DosageForm, @Strength, @SellingPrice, @ReorderLevel);
              SELECT CAST(SCOPE_IDENTITY() AS INT);", m);
    }

    // Overridden: editing must never change IsActive (SetActiveAsync does that).
    public override async Task<bool> UpdateAsync(Medicine m)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(
            @"UPDATE Medicines
              SET Name = @Name, GenericName = @GenericName, CategoryId = @CategoryId,
                  DosageForm = @DosageForm, Strength = @Strength,
                  SellingPrice = @SellingPrice, ReorderLevel = @ReorderLevel
              WHERE Id = @Id", m);
        return rows > 0;
    }

    // Medicines are never deleted, only deactivated (sales and batches refer to them).
    public override Task<bool> DeleteAsync(int id) =>
        throw new NotSupportedException("Medicines are never deleted. Use SetActiveAsync to deactivate them.");

    public async Task<bool> SetActiveAsync(int id, bool isActive)
    {
        using var conn = _db.Create();
        var rows = await conn.ExecuteAsync(
            "UPDATE Medicines SET IsActive = @isActive WHERE Id = @id", new { id, isActive });
        return rows > 0;
    }

    public async Task<bool> ExistsAsync(string name, string dosageForm, string? strength, int? excludeId = null)
    {
        using var conn = _db.Create();
        var count = await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1) FROM Medicines
              WHERE Name = @name AND DosageForm = @dosageForm
                AND ISNULL(Strength, '') = ISNULL(@strength, '')
                AND (@excludeId IS NULL OR Id <> @excludeId)",
            new { name, dosageForm, strength, excludeId });
        return count > 0;
    }

    public async Task<IEnumerable<LookupItem>> GetOptionsAsync()
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<LookupItem>(@"
            SELECT Id, Name + ISNULL(' ' + Strength, '') + ' (' + DosageForm + ')' AS Label
            FROM Medicines
            WHERE IsActive = 1
            ORDER BY Name, Strength");
    }
}