using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Purchases;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
public class PurchasesController : Controller
{
    private const int PageSize = 10;
    private const int MaxLines = 50;

    private readonly IPurchaseRepository _purchases;
    private readonly ISupplierRepository _suppliers;
    private readonly IMedicineRepository _medicines;

    public PurchasesController(IPurchaseRepository purchases, ISupplierRepository suppliers, IMedicineRepository medicines)
    {
        _purchases = purchases;
        _suppliers = suppliers;
        _medicines = medicines;
    }

    // ---------- History ----------
    public async Task<IActionResult> Index(int page = 1)
    {
        return View(await _purchases.GetPagedAsync(page, PageSize));
    }

    // ---------- Details ----------
    public async Task<IActionResult> Details(int id)
    {
        var purchase = await _purchases.GetDetailsAsync(id);
        return purchase == null ? NotFound() : View(purchase);
    }

    // ---------- Create ----------
    public async Task<IActionResult> Create()
    {
        var vm = new PurchaseCreateViewModel();
        vm.Lines.Add(new PurchaseLineViewModel());
        await LoadListsAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PurchaseCreateViewModel vm)
    {
        vm.Lines ??= new List<PurchaseLineViewModel>();

        await ValidateAsync(vm);

        if (!ModelState.IsValid)
        {
            if (vm.Lines.Count == 0) vm.Lines.Add(new PurchaseLineViewModel());
            await LoadListsAsync(vm);
            return View(vm);
        }

        var purchase = new Purchase
        {
            SupplierId = vm.SupplierId,
            PurchaseDate = vm.PurchaseDate.Date,
            TotalCost = vm.Lines.Sum(l => l.Quantity * l.CostPrice),   // computed here, never from the form
            CreatedById = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        };

        var batches = vm.Lines.Select(l => new Batch
        {
            MedicineId = l.MedicineId,
            BatchNumber = l.BatchNumber!.Trim(),
            ExpiryDate = l.ExpiryDate!.Value.Date,
            QuantityPurchased = l.Quantity,
            QuantityRemaining = l.Quantity,
            CostPrice = l.CostPrice
        }).ToList();

        var id = await _purchases.CreateAsync(purchase, batches);

        TempData["Success"] = $"Purchase #{id} was saved. {batches.Count} batch(es) added to stock.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Helpers ----------
    private async Task LoadListsAsync(PurchaseCreateViewModel vm)
    {
        vm.Suppliers = (await _suppliers.GetAllAsync())
            .Select(s => new SelectListItem(s.Name, s.Id.ToString()))
            .ToList();

        vm.Medicines = (await _medicines.GetOptionsAsync())
            .Select(m => new SelectListItem(m.Label, m.Id.ToString()))
            .ToList();
    }

    private async Task ValidateAsync(PurchaseCreateViewModel vm)
    {
        if (await _suppliers.GetByIdAsync(vm.SupplierId) == null)
            ModelState.AddModelError(nameof(vm.SupplierId), "Please select a supplier.");

        var today = DateTime.Today;
        if (vm.PurchaseDate.Date > today)
            ModelState.AddModelError(nameof(vm.PurchaseDate), "Purchase date cannot be in the future.");
        else if (vm.PurchaseDate.Date < today.AddYears(-1))
            ModelState.AddModelError(nameof(vm.PurchaseDate), "Purchase date cannot be more than a year ago.");

        if (vm.Lines.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Add at least one medicine line.");
            return;
        }
        if (vm.Lines.Count > MaxLines)
        {
            ModelState.AddModelError(string.Empty, $"A purchase can have at most {MaxLines} lines.");
            return;
        }

        var activeIds = (await _medicines.GetOptionsAsync()).Select(m => m.Id).ToHashSet();
        var seen = new HashSet<(int, string)>();

        for (int i = 0; i < vm.Lines.Count; i++)
        {
            var l = vm.Lines[i];
            var n = i + 1;
            l.BatchNumber = l.BatchNumber?.Trim();

            bool medicineOk = activeIds.Contains(l.MedicineId);
            if (!medicineOk)
                Error($"Line {n}: please select a medicine.");

            bool batchOk = !string.IsNullOrEmpty(l.BatchNumber);
            if (!batchOk) Error($"Line {n}: batch number is required.");
            else if (l.BatchNumber!.Length > 30) { batchOk = false; Error($"Line {n}: batch number is too long (max 30 characters)."); }

            if (l.ExpiryDate == null)
                Error($"Line {n}: expiry date is required.");
            else if (l.ExpiryDate.Value.Date <= today)
                Error($"Line {n}: expiry date must be in the future. Expired medicine cannot be added to stock.");
            else if (l.ExpiryDate.Value.Date > today.AddYears(15))
                Error($"Line {n}: expiry date looks wrong. Please check the year.");

            if (l.Quantity < 1 || l.Quantity > 100000)
                Error($"Line {n}: quantity must be between 1 and 100,000.");

            if (l.CostPrice <= 0 || l.CostPrice > 1000000)
                Error($"Line {n}: cost price must be greater than 0 and at most 1,000,000.");

            if (medicineOk && batchOk)
            {
                if (!seen.Add((l.MedicineId, l.BatchNumber!.ToUpperInvariant())))
                    Error($"Line {n}: batch {l.BatchNumber} is already used for this medicine in this purchase.");
                else if (await _purchases.BatchExistsAsync(l.MedicineId, l.BatchNumber))
                    Error($"Line {n}: batch {l.BatchNumber} already exists for this medicine. Use a different batch number.");
            }
        }
    }

    private void Error(string message) => ModelState.AddModelError(string.Empty, message);
}