using Microsoft.AspNetCore.Mvc.Rendering;

namespace Pharma_Track.ViewModels.Purchases;

public class PurchaseLineRowViewModel
{
    public string Index { get; set; } = "0";
    public PurchaseLineViewModel Line { get; set; } = new();
    public IEnumerable<SelectListItem> Medicines { get; set; } = Enumerable.Empty<SelectListItem>();
}
