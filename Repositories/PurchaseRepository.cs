using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Purchases;
using Pharma_Track.ViewModels.Shared;
using Microsoft.Extensions.Caching.Memory;

namespace Pharma_Track.Repositories;

public class PurchaseRepository : IPurchaseRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IMemoryCache _cache;

    public PurchaseRepository(IDbConnectionFactory db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<PagedList<PurchaseListItemViewModel>> GetPagedAsync(int page, int pageSize)
    {
        using var conn = _db.Create();

        var total = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Purchases");
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = (await conn.QueryAsync<PurchaseListItemViewModel>(@"
            SELECT p.Id, p.PurchaseDate, s.Name AS SupplierName, p.TotalCost,
                   (SELECT COUNT(*) FROM Batches b WHERE b.PurchaseId = p.Id) AS LineCount,
                   ISNULL(u.FullName, u.Email) AS RecordedBy
            FROM Purchases p
            JOIN Suppliers s ON s.Id = p.SupplierId
            LEFT JOIN AspNetUsers u ON u.Id = p.CreatedById
            ORDER BY p.PurchaseDate DESC, p.Id DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY",
            new { offset = (page - 1) * pageSize, pageSize })).ToList();

        return new PagedList<PurchaseListItemViewModel>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<PurchaseDetailsViewModel?> GetDetailsAsync(int id)
    {
        using var conn = _db.Create();

        var header = await conn.QuerySingleOrDefaultAsync<PurchaseDetailsViewModel>(@"
            SELECT p.Id, p.PurchaseDate, p.TotalCost, s.Name AS SupplierName,
                   ISNULL(u.FullName, u.Email) AS RecordedBy
            FROM Purchases p
            JOIN Suppliers s ON s.Id = p.SupplierId
            LEFT JOIN AspNetUsers u ON u.Id = p.CreatedById
            WHERE p.Id = @id", new { id });

        if (header == null) return null;

        var lines = await conn.QueryAsync<PurchaseDetailsLineViewModel>(@"
            SELECT m.Name + ISNULL(' ' + m.Strength, '') + ' (' + m.DosageForm + ')' AS MedicineName,
                   b.BatchNumber, b.ExpiryDate, b.QuantityPurchased, b.QuantityRemaining, b.CostPrice
            FROM Batches b
            JOIN Medicines m ON m.Id = b.MedicineId
            WHERE b.PurchaseId = @id
            ORDER BY b.Id", new { id });

        header.Lines = lines.ToList();
        return header;
    }

    // One purchase + all its batches, saved together or not at all
    public async Task<int> CreateAsync(Purchase purchase, IReadOnlyList<Batch> batches)
    {
        using var conn = _db.Create();
        conn.Open();
        using var tx = conn.BeginTransaction();   // disposed without Commit = rolled back

        var purchaseId = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Purchases (SupplierId, PurchaseDate, TotalCost, CreatedById)
            VALUES (@SupplierId, @PurchaseDate, @TotalCost, @CreatedById);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", purchase, tx);

        foreach (var b in batches) b.PurchaseId = purchaseId;

        await conn.ExecuteAsync(@"
            INSERT INTO Batches (MedicineId, PurchaseId, BatchNumber, ExpiryDate,
                                 QuantityPurchased, QuantityRemaining, CostPrice)
            VALUES (@MedicineId, @PurchaseId, @BatchNumber, @ExpiryDate,
                    @QuantityPurchased, @QuantityRemaining, @CostPrice)", batches, tx);

        tx.Commit();
        _cache.Remove(CacheKeys.AlertCount);   // new stock changes low-stock and expiry counts
        return purchaseId;
    }

    public async Task<bool> BatchExistsAsync(int medicineId, string batchNumber)
    {
        using var conn = _db.Create();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM Batches WHERE MedicineId = @medicineId AND BatchNumber = @batchNumber",
            new { medicineId, batchNumber });
        return count > 0;
    }
}