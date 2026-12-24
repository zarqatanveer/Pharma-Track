using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Alerts;

namespace Pharma_Track.Repositories;

public class AlertRepository : IAlertRepository
{
    private readonly IDbConnectionFactory _db;

    public AlertRepository(IDbConnectionFactory db)
    {
        _db = db;
    }

    private const string MedicineDisplayName =
        "m.Name + ISNULL(' ' + m.Strength, '') + ' (' + m.DosageForm + ')'";

    public async Task<AlertsViewModel> GetAlertsAsync()
    {
        using var conn = _db.Create();
        var today = DateTime.Today;
        var soonLimit = today.AddDays(60);

        // Stock = non-expired batches only (same definition as the Stock page)
        var lowStock = (await conn.QueryAsync<LowStockAlertItem>($@"
            SELECT m.Id AS MedicineId, {MedicineDisplayName} AS Name,
                   ISNULL(SUM(b.QuantityRemaining), 0) AS Stock, m.ReorderLevel
            FROM Medicines m
            LEFT JOIN Batches b ON b.MedicineId = m.Id AND b.ExpiryDate >= @today
            WHERE m.IsActive = 1
            GROUP BY m.Id, m.Name, m.Strength, m.DosageForm, m.ReorderLevel
            HAVING ISNULL(SUM(b.QuantityRemaining), 0) <= m.ReorderLevel
            ORDER BY ISNULL(SUM(b.QuantityRemaining), 0), m.Name",
            new { today })).ToList();

        var expiring = (await conn.QueryAsync<BatchAlertItem>($@"
            SELECT b.Id AS BatchId, {MedicineDisplayName} AS MedicineName,
                   b.BatchNumber, b.ExpiryDate, b.QuantityRemaining
            FROM Batches b
            JOIN Medicines m ON m.Id = b.MedicineId
            WHERE b.QuantityRemaining > 0
              AND b.ExpiryDate >= @today AND b.ExpiryDate <= @soonLimit
            ORDER BY b.ExpiryDate, b.Id",
            new { today, soonLimit })).ToList();

        var expired = (await conn.QueryAsync<BatchAlertItem>($@"
            SELECT b.Id AS BatchId, {MedicineDisplayName} AS MedicineName,
                   b.BatchNumber, b.ExpiryDate, b.QuantityRemaining
            FROM Batches b
            JOIN Medicines m ON m.Id = b.MedicineId
            WHERE b.QuantityRemaining > 0 AND b.ExpiryDate < @today
            ORDER BY b.ExpiryDate, b.Id",
            new { today })).ToList();

        return new AlertsViewModel
        {
            LowStock = lowStock,
            ExpiringSoon = expiring,
            Expired = expired
        };
    }
}
