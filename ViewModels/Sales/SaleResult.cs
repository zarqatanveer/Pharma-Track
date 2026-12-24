namespace Pharma_Track.ViewModels.Sales
{
    public class SaleResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public int SaleId { get; set; }
        public string? InvoiceNumber { get; set; }

        public static SaleResult Fail(string error) =>
            new() { Success = false, Error = error };

        public static SaleResult Ok(int saleId, string invoiceNumber) =>
            new() { Success = true, SaleId = saleId, InvoiceNumber = invoiceNumber };
    }
}
