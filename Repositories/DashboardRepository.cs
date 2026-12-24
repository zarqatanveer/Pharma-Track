using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Dashboard;

namespace Pharma_Track.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly IDbConnectionFactory _db;

    public DashboardRepository(IDbConnectionFactory db)
    {
        _db = db;
    }

    public async Task<DashboardSummary> GetSummaryAsync()
    {
        using var conn = _db.Create();

        var sales = await conn.QuerySingleAsync<DashboardSummary>(@"
            SELECT COUNT(*) AS TodaySalesCount,
                   ISNULL(SUM(TotalAmount), 0) AS TodaySalesTotal
            FROM Sales
            WHERE CAST(SaleDate AS date) = @today",
            new { today = DateTime.Today });

        sales.TotalMedicines = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Medicines WHERE IsActive = 1");

        return sales;
    }
}