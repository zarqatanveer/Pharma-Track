using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma_Track.Models;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
public class CategoriesController : Controller
{
    private readonly ICategoryRepository _categories;

    public CategoriesController(ICategoryRepository categories)
    {
        _categories = categories;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _categories.GetAllAsync());
    }

    // ---------- Create ----------
    public IActionResult Create() => View(new Category());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Category model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;

        if (await _categories.NameExistsAsync(model.Name))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");

        if (!ModelState.IsValid) return View(model);

        await _categories.AddAsync(model);
        TempData["Success"] = $"Category \"{model.Name}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Edit ----------
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categories.GetByIdAsync(id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Category model)
    {
        if (id != model.Id) return BadRequest();

        model.Name = model.Name?.Trim() ?? string.Empty;

        if (await _categories.NameExistsAsync(model.Name, model.Id))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");

        if (!ModelState.IsValid) return View(model);

        if (!await _categories.UpdateAsync(model)) return NotFound();

        TempData["Success"] = "Category was updated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Delete ----------
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _categories.GetByIdAsync(id);
        if (category == null) return NotFound();

        ViewBag.InUse = await _categories.IsInUseAsync(id);
        return View(category);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await _categories.IsInUseAsync(id))
        {
            TempData["Error"] = "This category is used by medicines and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        await _categories.DeleteAsync(id);
        TempData["Success"] = "Category was deleted.";
        return RedirectToAction(nameof(Index));
    }
}