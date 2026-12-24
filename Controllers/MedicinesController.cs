using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Medicines;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
public class MedicinesController : Controller
{
    private const int PageSize = 8;

    private readonly IMedicineRepository _medicines;
    private readonly ICategoryRepository _categories;

    public MedicinesController(IMedicineRepository medicines, ICategoryRepository categories)
    {
        _medicines = medicines;
        _categories = categories;
    }

    // ---------- List ----------
    public async Task<IActionResult> Index(string? search, int? categoryId, bool showInactive = false, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        var vm = new MedicineIndexViewModel
        {
            Medicines = await _medicines.GetPagedAsync(search, categoryId, showInactive, page, PageSize),
            Search = search,
            CategoryId = categoryId,
            ShowInactive = showInactive,
            Categories = (await _categories.GetAllAsync())
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == categoryId))
                .ToList()
        };
        return View(vm);
    }

    // ---------- Create ----------
    public async Task<IActionResult> Create()
    {
        var vm = new MedicineFormViewModel { ReorderLevel = 10 };
        await LoadCategoriesAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,GenericName,CategoryId,DosageForm,Strength,SellingPrice,ReorderLevel")] MedicineFormViewModel vm)
    {
        Normalize(vm);
        await ValidateAsync(vm);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(vm);
            return View(vm);
        }

        await _medicines.AddAsync(ToEntity(vm));
        TempData["Success"] = $"Medicine \"{vm.Name}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Edit ----------
    public async Task<IActionResult> Edit(int id)
    {
        var m = await _medicines.GetByIdAsync(id);
        if (m == null) return NotFound();

        var vm = new MedicineFormViewModel
        {
            Id = m.Id,
            Name = m.Name,
            GenericName = m.GenericName,
            CategoryId = m.CategoryId,
            DosageForm = m.DosageForm,
            Strength = m.Strength,
            SellingPrice = m.SellingPrice,
            ReorderLevel = m.ReorderLevel
        };
        await LoadCategoriesAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,GenericName,CategoryId,DosageForm,Strength,SellingPrice,ReorderLevel")] MedicineFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        Normalize(vm);
        await ValidateAsync(vm);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(vm);
            return View(vm);
        }

        if (!await _medicines.UpdateAsync(ToEntity(vm))) return NotFound();

        TempData["Success"] = "Medicine was updated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Deactivate / Activate ----------
    public async Task<IActionResult> Deactivate(int id)
    {
        var m = await _medicines.GetByIdAsync(id);
        return m == null ? NotFound() : View(m);
    }

    [HttpPost, ActionName("Deactivate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateConfirmed(int id)
    {
        if (!await _medicines.SetActiveAsync(id, false)) return NotFound();
        TempData["Success"] = "Medicine was deactivated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id)
    {
        if (!await _medicines.SetActiveAsync(id, true)) return NotFound();
        TempData["Success"] = "Medicine was activated.";
        return RedirectToAction(nameof(Index), new { showInactive = true });
    }

    // ---------- Helpers ----------
    private async Task LoadCategoriesAsync(MedicineFormViewModel vm)
    {
        vm.Categories = (await _categories.GetAllAsync())
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToList();
    }

    private static void Normalize(MedicineFormViewModel vm)
    {
        vm.Name = vm.Name?.Trim() ?? string.Empty;
        vm.GenericName = string.IsNullOrWhiteSpace(vm.GenericName) ? null : vm.GenericName.Trim();
        vm.Strength = string.IsNullOrWhiteSpace(vm.Strength) ? null : vm.Strength.Trim();
    }

    private async Task ValidateAsync(MedicineFormViewModel vm)
    {
        if (!string.IsNullOrEmpty(vm.DosageForm) &&
            !MedicineFormViewModel.DosageFormOptions.Contains(vm.DosageForm))
            ModelState.AddModelError(nameof(vm.DosageForm), "Please select a valid dosage form.");

        if (vm.CategoryId > 0 && await _categories.GetByIdAsync(vm.CategoryId) == null)
            ModelState.AddModelError(nameof(vm.CategoryId), "The selected category does not exist.");

        if (ModelState.IsValid &&
            await _medicines.ExistsAsync(vm.Name, vm.DosageForm, vm.Strength, vm.Id == 0 ? null : vm.Id))
            ModelState.AddModelError(nameof(vm.Name),
                "A medicine with the same name, strength and form already exists.");
    }

    private static Medicine ToEntity(MedicineFormViewModel vm) => new()
    {
        Id = vm.Id,
        Name = vm.Name,
        GenericName = vm.GenericName,
        CategoryId = vm.CategoryId,
        DosageForm = vm.DosageForm,
        Strength = vm.Strength,
        SellingPrice = vm.SellingPrice,
        ReorderLevel = vm.ReorderLevel
    };
}