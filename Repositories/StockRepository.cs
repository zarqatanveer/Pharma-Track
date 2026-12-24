using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Shared;
using Pharma_Track.ViewModels.Stock;

namespace Pharma_Track.Repositories;

public class StockRepository : IStockRepository
{
    public const int ExpiringDays = 60;

    private readonly IDbConnectionFactory _db;

    public StockRepository(IDbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<PagedList<StockRowViewModel>> GetPagedAsync(string? search, string status, int page, int pageSize)
    {
        using var conn = _db.Create();

        var today = DateTime.Today;
        var soon = today.AddDays(ExpiringDays);

        // Fixed text chosen by a switch (never user input), so it is safe to put in the SQL
        string statusSql = status switch
        {
            "expiring" => "b.QuantityRemaining > 0 AND b.ExpiryDate >= @today AND b.ExpiryDate <= @soon",
            "expired" => "b.QuantityRemaining > 0 AND b.ExpiryDate < @today",
            "empty" => "b.QuantityRemaining = 0",
            "all" => "1 = 1",
            _ => "b.QuantityRemaining > 0 AND b.ExpiryDate >= @today"      // available
        };

        string where = $@"
            WHERE ({statusSql})
              AND (@pattern IS NULL OR m.Name LIKE @pattern ESCAPE '\'
                                    OR m.GenericName LIKE @pattern ESCAPE '\'
                                    OR b.BatchNumber LIKE @pattern ESCAPE '\')";

        var filters = new { today, soon, pattern = SqlHelpers.LikePattern(search) };

        var total = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Batches b JOIN Medicines m ON m.Id = b.MedicineId {where}", filters);

        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var rows = (await conn.QueryAsync<StockRowViewModel>($@"
            SELECT b.Id AS BatchId, b.MedicineId, b.PurchaseId,
                   m.Name + ISNULL(' ' + m.Strength, '') + ' (' + m.DosageForm + ')' AS MedicineName,
                   b.BatchNumber, b.ExpiryDate, b.QuantityPurchased, b.QuantityRemaining, b.CostPrice,
                   CAST(CASE WHEN b.QuantityRemaining > 0 AND b.ExpiryDate >= @today
                              AND NOT EXISTS (
                                  SELECT 1 FROM Batches x
                                  WHERE x.MedicineId = b.MedicineId
                                    AND x.QuantityRemaining > 0 AND x.ExpiryDate >= @today
                                    AND (x.ExpiryDate < b.ExpiryDate
                                         OR (x.ExpiryDate = b.ExpiryDate AND x.Id < b.Id)))
                        THEN 1 ELSE 0 END AS BIT) AS SellsFirst
            FROM Batches b
            JOIN Medicines m ON m.Id = b.MedicineId
            {where}
            ORDER BY m.Name, m.Strength, b.ExpiryDate, b.Id
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY",
            new { filters.today, filters.soon, filters.pattern, offset = (page - 1) * pageSize, pageSize })).ToList();

        return new PagedList<StockRowViewModel>
        {
            Items = rows,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<StockSummaryViewModel> GetSummaryAsync()
    {
        using var conn = _db.Create();
        var today = DateTime.Today;

        return await conn.QuerySingleAsync<StockSummaryViewModel>(@"
            SELECT
              ISNULL(SUM(CASE WHEN QuantityRemaining > 0 AND ExpiryDate >= @today THEN 1 ELSE 0 END), 0) AS InStock,
              ISNULL(SUM(CASE WHEN QuantityRemaining > 0 AND ExpiryDate >= @today AND ExpiryDate <= @soon THEN 1 ELSE 0 END), 0) AS ExpiringSoon,
              ISNULL(SUM(CASE WHEN QuantityRemaining > 0 AND ExpiryDate < @today THEN 1 ELSE 0 END), 0) AS Expired
            FROM Batches",
            new { today, soon = today.AddDays(ExpiringDays) });
    }
}