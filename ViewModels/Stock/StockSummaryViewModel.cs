namespace Pharma_Track.ViewModels.Stock;

public class StockSummaryViewModel
{
    public int InStock { get; set; }        // batches with units left and not expired
    public int ExpiringSoon { get; set; }   // ...of those, expiring within 60 days
    public int Expired { get; set; }        // expired batches that still have units
}
