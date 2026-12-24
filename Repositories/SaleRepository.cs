using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Sales;
using Pharma_Track.ViewModels.Shared;
using Microsoft.Extensions.Caching.Memory;
namespace Pharma_Track.Repositories;

public class SaleRepository : ISaleRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IMemoryCache _cache;

    public SaleRepository(IDbConnectionFactory db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    // Private helper types
    private class BatchRow
    {
        public int Id { get; set; }
        public int QuantityRemaining { get; set; }
    }

    private class MedicineRow
    {
        public decimal SellingPrice { get; set; }
        public bool IsActive { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private class PlannedItem
    {
        public int MedicineId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public List<(int BatchId, int Taken)> Batches { get; } = new();
    }

    // Used to stop the transaction with a friendly message
    private class SaleRuleException : Exception
    {
        public SaleRuleException(string message) : base(message) { }
    }

    public async Task<InvoiceViewModel?> GetInvoiceAsync(int saleId)
    {
        using var conn = _db.Create();

        var invoice = await conn.QuerySingleOrDefaultAsync<InvoiceViewModel>(@"
            SELECT s.Id, s.InvoiceNumber, s.SaleDate,
                   ISNULL(u.FullName, u.Email) AS CashierName,
                   s.Subtotal, s.DiscountPercent, s.TotalAmount
            FROM Sales s
            LEFT JOIN AspNetUsers u ON u.Id = s.CashierId
            WHERE s.Id = @saleId", new { saleId });

        if (invoice == null) return null;

        var lines = (await conn.QueryAsync<InvoiceLineViewModel>($@"
            SELECT si.Id AS SaleItemId, {MedicineDisplayName} AS MedicineName,
                   si.Quantity, si.UnitPrice
            FROM SaleItems si
            JOIN Medicines m ON m.Id = si.MedicineId
            WHERE si.SaleId = @saleId
            ORDER BY si.Id", new { saleId })).ToList();

        var batches = (await conn.QueryAsync<InvoiceBatchViewModel>(@"
            SELECT sib.SaleItemId, b.BatchNumber, b.ExpiryDate, sib.QuantityTaken
            FROM SaleItemBatches sib
            JOIN SaleItems si ON si.Id = sib.SaleItemId
            JOIN Batches b ON b.Id = sib.BatchId
            WHERE si.SaleId = @saleId
            ORDER BY b.ExpiryDate, b.Id", new { saleId })).ToList();

        foreach (var line in lines)
            line.Batches = batches.Where(b => b.SaleItemId == line.SaleItemId).ToList();

        invoice.Lines = lines;
        return invoice;
    }

    public async Task<PagedList<SaleHistoryItemViewModel>> GetHistoryAsync(
        string? search, DateTime? date, int page, int pageSize)
    {
        using var conn = _db.Create();

        string? pattern = string.IsNullOrWhiteSpace(search) ? null : "%" + search.Trim() + "%";
        var dateOnly = date?.Date;

        var total = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Sales s
            WHERE (@pattern IS NULL OR s.InvoiceNumber LIKE @pattern)
              AND (@dateOnly IS NULL OR CAST(s.SaleDate AS date) = @dateOnly)",
            new { pattern, dateOnly });

        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = (await conn.QueryAsync<SaleHistoryItemViewModel>(@"
            SELECT s.Id, s.InvoiceNumber, s.SaleDate,
                   ISNULL(u.FullName, u.Email) AS CashierName,
                   (SELECT COUNT(*) FROM SaleItems si WHERE si.SaleId = s.Id) AS ItemCount,
                   s.TotalAmount
            FROM Sales s
            LEFT JOIN AspNetUsers u ON u.Id = s.CashierId
            WHERE (@pattern IS NULL OR s.InvoiceNumber LIKE @pattern)
              AND (@dateOnly IS NULL OR CAST(s.SaleDate AS date) = @dateOnly)
            ORDER BY s.SaleDate DESC, s.Id DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY",
            new { pattern, dateOnly, offset = (page - 1) * pageSize, pageSize })).ToList();

        return new PagedList<SaleHistoryItemViewModel>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }
    public async Task<int> GetAvailableStockAsync(int medicineId)
    {
        using var conn = _db.Create();

        return await conn.ExecuteScalarAsync<int>(@"
            SELECT ISNULL(SUM(QuantityRemaining), 0)
            FROM Batches
            WHERE MedicineId = @medicineId
              AND ExpiryDate >= @today
              AND QuantityRemaining > 0",
            new { medicineId, today = DateTime.Today });
    }
    private const string MedicineDisplayName =
    "m.Name + ISNULL(' ' + m.Strength, '') + ' (' + m.DosageForm + ')'";

    public async Task<List<MedicineOptionViewModel>> SearchSellableAsync(string? term)
    {
        using var conn = _db.Create();

        string? pattern = string.IsNullOrWhiteSpace(term) ? null : "%" + term.Trim() + "%";

        var sql = $@"
            SELECT TOP 30 m.Id, {MedicineDisplayName} AS Name, m.SellingPrice AS Price,
                   ISNULL(SUM(b.QuantityRemaining), 0) AS Stock
            FROM Medicines m
            LEFT JOIN Batches b ON b.MedicineId = m.Id
                               AND b.ExpiryDate >= @today
                               AND b.QuantityRemaining > 0
            WHERE m.IsActive = 1
              AND (@pattern IS NULL OR m.Name LIKE @pattern OR m.GenericName LIKE @pattern)
            GROUP BY m.Id, m.Name, m.Strength, m.DosageForm, m.SellingPrice
            HAVING ISNULL(SUM(b.QuantityRemaining), 0) > 0
            ORDER BY m.Name";

        return (await conn.QueryAsync<MedicineOptionViewModel>(sql,
            new { today = DateTime.Today, pattern })).ToList();
    }

    public async Task<MedicineOptionViewModel?> GetSellableAsync(int medicineId)
    {
        using var conn = _db.Create();

        var sql = $@"
            SELECT m.Id, {MedicineDisplayName} AS Name, m.SellingPrice AS Price,
                   ISNULL(SUM(b.QuantityRemaining), 0) AS Stock
            FROM Medicines m
            LEFT JOIN Batches b ON b.MedicineId = m.Id
                               AND b.ExpiryDate >= @today
                               AND b.QuantityRemaining > 0
            WHERE m.Id = @medicineId AND m.IsActive = 1
            GROUP BY m.Id, m.Name, m.Strength, m.DosageForm, m.SellingPrice";

        return await conn.QuerySingleOrDefaultAsync<MedicineOptionViewModel>(sql,
            new { today = DateTime.Today, medicineId });
    }

    public async Task<SaleResult> CompleteSaleAsync(
        string cashierId,
        IEnumerable<SaleLine> lines,
        decimal discountPercent)
    {
        // ---- Validation (server side) ----
        if (string.IsNullOrWhiteSpace(cashierId))
            return SaleResult.Fail("Cashier could not be identified.");

        if (discountPercent < 0 || discountPercent > 100)
            return SaleResult.Fail("Discount must be between 0 and 100.");

        // Merge duplicate medicine lines
        var merged = lines
            .GroupBy(l => l.MedicineId)
            .Select(g => new SaleLine
            {
                MedicineId = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .OrderBy(l => l.MedicineId) // consistent lock order
            .ToList();

        if (merged.Count == 0)
            return SaleResult.Fail("The cart is empty.");

        if (merged.Any(l => l.Quantity <= 0))
            return SaleResult.Fail("Every quantity must be at least 1.");

        using var conn = _db.Create();
        conn.Open();
        using var tx = conn.BeginTransaction();   // disposed without Commit = rolled back

        try
        {
            var today = DateTime.Today;
            var plan = new List<PlannedItem>();

            // ---- Pass 1: check stock and deduct batches (FEFO) ----
            foreach (var line in merged)
            {
                var med = await conn.QuerySingleOrDefaultAsync<MedicineRow>(
                    "SELECT Name, SellingPrice, IsActive FROM Medicines WHERE Id = @Id",
                    new { Id = line.MedicineId }, tx);

                if (med == null)
                    throw new SaleRuleException("A medicine in the cart no longer exists.");
                if (!med.IsActive)
                    throw new SaleRuleException($"\"{med.Name}\" is deactivated and cannot be sold.");

                var batches = (await conn.QueryAsync<BatchRow>(@"
                    SELECT Id, QuantityRemaining
                    FROM Batches WITH (UPDLOCK, ROWLOCK)
                    WHERE MedicineId = @MedicineId
                      AND ExpiryDate >= @Today
                      AND QuantityRemaining > 0
                    ORDER BY ExpiryDate, Id",
                    new { line.MedicineId, Today = today }, tx)).ToList();

                var available = batches.Sum(b => b.QuantityRemaining);
                if (available < line.Quantity)
                    throw new SaleRuleException(
                        $"Not enough stock for \"{med.Name}\". Requested {line.Quantity}, available {available}.");

                var item = new PlannedItem
                {
                    MedicineId = line.MedicineId,
                    Quantity = line.Quantity,
                    UnitPrice = med.SellingPrice // from DB, never from the form
                };

                var left = line.Quantity;
                foreach (var b in batches)
                {
                    if (left == 0) break;
                    var take = Math.Min(left, b.QuantityRemaining);

                    await conn.ExecuteAsync(
                        "UPDATE Batches SET QuantityRemaining = QuantityRemaining - @Take WHERE Id = @Id",
                        new { Take = take, b.Id }, tx);

                    item.Batches.Add((b.Id, take));
                    left -= take;
                }

                plan.Add(item);
            }

            // ---- Totals (server side) ----
            var subtotal = plan.Sum(p => p.Quantity * p.UnitPrice);
            var total = Math.Round(subtotal * (1 - discountPercent / 100m), 2);

            // ---- Invoice number from the sequence ----
            var invoiceNumber = await conn.ExecuteScalarAsync<string>(
                "SELECT 'INV-' + CAST(NEXT VALUE FOR dbo.InvoiceNumberSeq AS varchar(20))",
                transaction: tx) ?? throw new InvalidOperationException("Invoice number failed.");

            // ---- Pass 2: insert Sale, SaleItems, SaleItemBatches ----
            var saleId = await conn.ExecuteScalarAsync<int>(@"
                INSERT INTO Sales (InvoiceNumber, SaleDate, CashierId, Subtotal, DiscountPercent, TotalAmount)
                OUTPUT INSERTED.Id
                VALUES (@InvoiceNumber, @SaleDate, @CashierId, @Subtotal, @DiscountPercent, @TotalAmount)",
                new
                {
                    InvoiceNumber = invoiceNumber,
                    SaleDate = DateTime.Now,
                    CashierId = cashierId,
                    Subtotal = subtotal,
                    DiscountPercent = discountPercent,
                    TotalAmount = total
                }, tx);

            foreach (var item in plan)
            {
                var saleItemId = await conn.ExecuteScalarAsync<int>(@"
                    INSERT INTO SaleItems (SaleId, MedicineId, Quantity, UnitPrice)
                    OUTPUT INSERTED.Id
                    VALUES (@SaleId, @MedicineId, @Quantity, @UnitPrice)",
                    new { SaleId = saleId, item.MedicineId, item.Quantity, item.UnitPrice }, tx);

                foreach (var (batchId, taken) in item.Batches)
                {
                    await conn.ExecuteAsync(@"
                        INSERT INTO SaleItemBatches (SaleItemId, BatchId, QuantityTaken)
                        VALUES (@SaleItemId, @BatchId, @QuantityTaken)",
                        new { SaleItemId = saleItemId, BatchId = batchId, QuantityTaken = taken }, tx);
                }
            }

            tx.Commit();
            _cache.Remove(CacheKeys.AlertCount);   // stock changed, so the badge must be recalculated
            return SaleResult.Ok(saleId, invoiceNumber);
        }
        catch (SaleRuleException ex)
        {
            tx.Rollback();
            return SaleResult.Fail(ex.Message);
        }
        catch
        {
            tx.Rollback();
            throw; // real errors (DB down, etc.) should not be hidden
        }
    }
}