namespace Pharma_Track.Models;

public class Medicine
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? GenericName { get; set; }
    public int CategoryId { get; set; }
    public string DosageForm { get; set; } = string.Empty;
    public string? Strength { get; set; }                     
    public decimal SellingPrice { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;               
}