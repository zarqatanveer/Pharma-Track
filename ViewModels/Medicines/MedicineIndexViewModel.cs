using Microsoft.AspNetCore.Mvc.Rendering;
using Pharma_Track.ViewModels.Shared;

namespace Pharma_Track.ViewModels.Medicines;

public class MedicineIndexViewModel
{
    public PagedList<MedicineListItemViewModel> Medicines { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public bool ShowInactive { get; set; }
    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();
}