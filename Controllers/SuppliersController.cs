using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
public class SuppliersController : Controller
{
    private readonly ISupplierRepository _suppliers;

    public SuppliersController(ISupplierRepository suppliers)
    {
        _suppliers = suppliers;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _suppliers.GetAllAsync());
    }

    // ---------- Create ----------
    public IActionResult Create() => View(new Supplier());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Phone,Address")] Supplier model)
    {
        Clean(model);
        if (!ModelState.IsValid) return View(model);

        await _suppliers.AddAsync(model);
        TempData["Success"] = $"Supplier \"{model.Name}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Edit ----------
    public async Task<IActionResult> Edit(int id)
    {
        var supplier = await _suppliers.GetByIdAsync(id);
        return supplier == null ? NotFound() : View(supplier);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Phone,Address")] Supplier model)
    {
        if (id != model.Id) return BadRequest();

        Clean(model);
        if (!ModelState.IsValid) return View(model);

        if (!await _suppliers.UpdateAsync(model)) return NotFound();

        TempData["Success"] = "Supplier was updated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Delete ----------
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await _suppliers.GetByIdAsync(id);
        if (supplier == null) return NotFound();

        ViewBag.InUse = await _suppliers.IsInUseAsync(id);
        return View(supplier);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await _suppliers.IsInUseAsync(id))
        {
            TempData["Error"] = "This supplier has purchases and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        await _suppliers.DeleteAsync(id);
        TempData["Success"] = "Supplier was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // Trim text, and store empty optional fields as NULL, not as ""
    private static void Clean(Supplier s)
    {
        s.Name = s.Name?.Trim() ?? string.Empty;
        s.Phone = string.IsNullOrWhiteSpace(s.Phone) ? null : s.Phone.Trim();
        s.Address = string.IsNullOrWhiteSpace(s.Address) ? null : s.Address.Trim();
    }
}