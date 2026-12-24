using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Pharma_Track.ViewModels.Medicines;

public class MedicineFormViewModel
{
    public static readonly string[] DosageFormOptions =
        { "Tablet", "Capsule", "Syrup", "Injection", "Drops", "Cream", "Ointment", "Inhaler", "Other" };

    public int Id { get; set; }

    [Required(ErrorMessage = "Medicine name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Generic name")]
    [StringLength(100)]
    public string? GenericName { get; set; }

    [Display(Name = "Category")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    public int CategoryId { get; set; }

    [Display(Name = "Dosage form")]
    [Required(ErrorMessage = "Please select a dosage form.")]
    public string DosageForm { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Strength { get; set; }

    [Display(Name = "Selling price (Rs)")]
    [Range(0.01, 1000000, ErrorMessage = "Enter a price between 0.01 and 1,000,000.")]
    public decimal SellingPrice { get; set; }

    [Display(Name = "Reorder level")]
    [Range(0, 100000, ErrorMessage = "Enter a number between 0 and 100,000.")]
    public int ReorderLevel { get; set; }

    // Dropdown data: filled by the controller, never posted by the form
    [ValidateNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();

    [ValidateNever]
    public IEnumerable<SelectListItem> DosageForms =>
        DosageFormOptions.Select(d => new SelectListItem(d, d));
}