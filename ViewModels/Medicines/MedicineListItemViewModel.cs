namespace Pharma_Track.ViewModels.Medicines;

public class MedicineListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? GenericName { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string DosageForm { get; set; } = string.Empty;
    public string? Strength { get; set; }
    public decimal SellingPrice { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsActive { get; set; }
    public int Stock { get; set; }          // from batches, expired ones excluded
}