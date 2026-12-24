using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Pharma_Track.ViewModels.Purchases;

public class PurchaseCreateViewModel
{
    [Display(Name = "Supplier")]
    public int SupplierId { get; set; }

    [Display(Name = "Purchase date")]
    public DateTime PurchaseDate { get; set; } = DateTime.Today;

    public List<PurchaseLineViewModel> Lines { get; set; } = new();

    [ValidateNever]
    public IEnumerable<SelectListItem> Suppliers { get; set; } = Enumerable.Empty<SelectListItem>();

    [ValidateNever]
    public IEnumerable<SelectListItem> Medicines { get; set; } = Enumerable.Empty<SelectListItem>();
}
