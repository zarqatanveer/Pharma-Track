using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pharma_Track.Data;
using Pharma_Track.ViewModels.Users;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
public class UsersController : Controller
{
    private static readonly string[] AllowedRoles = { "Pharmacist", "Cashier" };
    private readonly UserManager<ApplicationUser> _users;

    public UsersController(UserManager<ApplicationUser> users)
    {
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var list = await _users.Users
            .OrderBy(u => u.FullName).ThenBy(u => u.Email)
            .ToListAsync();

        var vm = new UsersIndexViewModel { CurrentUserId = _users.GetUserId(User) ?? string.Empty };

        foreach (var u in list)
        {
            var roles = await _users.GetRolesAsync(u);
            var role = roles.Contains("Pharmacist") ? "Pharmacist"
                     : roles.Contains("Cashier") ? "Cashier" : "None";

            decimal? limit = null;
            if (role == "Cashier")
            {
                var claim = (await _users.GetClaimsAsync(u))
                    .FirstOrDefault(c => c.Type == AppClaims.MaxDiscountPercent);
                limit = claim != null &&
                        decimal.TryParse(claim.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var v)
                    ? v
                    : AppClaims.DefaultMaxDiscountPercent;
            }

            vm.Users.Add(new UserListItemViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                Role = role,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                DiscountLimit = limit
            });
        }

        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string id, string role)
    {
        if (!AllowedRoles.Contains(role))
        {
            TempData["Error"] = "Invalid role.";
            return RedirectToAction(nameof(Index));
        }

        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "You cannot change your own role.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        var current = await _users.GetRolesAsync(user);
        if (current.Contains(role) && current.Count == 1)
        {
            TempData["Success"] = $"{user.Email} is already a {role}.";
            return RedirectToAction(nameof(Index));
        }

        if (current.Contains("Pharmacist") && role != "Pharmacist" && await ActivePharmacistCountAsync() <= 1)
        {
            TempData["Error"] = "There must be at least one active Pharmacist.";
            return RedirectToAction(nameof(Index));
        }

        var removed = await _users.RemoveFromRolesAsync(user, current);
        var added = removed.Succeeded ? await _users.AddToRoleAsync(user, role) : removed;
        if (!added.Succeeded)
        {
            TempData["Error"] = "Could not change the role: " +
                string.Join(" ", added.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Index));
        }

        // Forces the user to sign in again so old role claims stop working
        await _users.UpdateSecurityStampAsync(user);

        TempData["Success"] = $"{user.Email} is now a {role}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDiscountLimit(string id, decimal limit)
    {
        if (limit < 0 || limit > 100)
        {
            TempData["Error"] = "The discount limit must be between 0 and 100.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (!await _users.IsInRoleAsync(user, "Cashier"))
        {
            TempData["Error"] = "Only Cashiers have a discount limit.";
            return RedirectToAction(nameof(Index));
        }

        var newClaim = new Claim(AppClaims.MaxDiscountPercent,
            limit.ToString("0.##", CultureInfo.InvariantCulture));
        var existing = (await _users.GetClaimsAsync(user))
            .FirstOrDefault(c => c.Type == AppClaims.MaxDiscountPercent);

        var result = existing == null
            ? await _users.AddClaimAsync(user, newClaim)
            : await _users.ReplaceClaimAsync(user, existing, newClaim);

        if (!result.Succeeded)
        {
            TempData["Error"] = "Could not save the limit.";
            return RedirectToAction(nameof(Index));
        }

        // The old limit is inside the Cashier's login cookie, so they must sign in again
        await _users.UpdateSecurityStampAsync(user);

        TempData["Success"] = $"{user.Email} can now give discounts up to {limit:0.##}%.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (user.IsActive
            && await _users.IsInRoleAsync(user, "Pharmacist")
            && await ActivePharmacistCountAsync() <= 1)
        {
            TempData["Error"] = "There must be at least one active Pharmacist.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            TempData["Error"] = "Could not update the user.";
            return RedirectToAction(nameof(Index));
        }

        if (!user.IsActive)
            await _users.UpdateSecurityStampAsync(user);   // kicks out any open session

        TempData["Success"] = user.IsActive
            ? $"{user.Email} was activated."
            : $"{user.Email} was deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<int> ActivePharmacistCountAsync()
    {
        var pharmacists = await _users.GetUsersInRoleAsync("Pharmacist");
        return pharmacists.Count(p => p.IsActive);
    }
}