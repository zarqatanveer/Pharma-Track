
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma_Track.Data;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Sales;
using System.Globalization;
using Pharma_Track.Services;
namespace Pharma_Track.Controllers;

[Authorize]   // roles are set per action below
public class SalesController : Controller
{
    private const string CartKey = "SaleCart";
    private const int HistoryPageSize = 10;

    private readonly ISaleRepository _sales;
    private readonly ILiveUpdateService _live;

    public SalesController(ISaleRepository sales, ILiveUpdateService live)
    {
        _sales = sales;
        _live = live;
    }

    private List<CartItem> GetCart() =>
        HttpContext.Session.GetJson<List<CartItem>>(CartKey)
        ?? new List<CartItem>();

    private void SaveCart(List<CartItem> cart) =>
        HttpContext.Session.SetJson(CartKey, cart);

    // The limit comes from the Cashier's claim
    // stored in AspNetUserClaims and carried in the login cookie.
    private decimal GetDiscountLimit()
    {
        var claim = User.FindFirst(AppClaims.MaxDiscountPercent);

        if (claim != null &&
            decimal.TryParse(
                claim.Value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var limit))
        {
            return Math.Clamp(limit, 0m, 100m);
        }

        return AppClaims.DefaultMaxDiscountPercent;
    }

    // ---------- Cashier only ----------

    [Authorize(Roles = "Cashier")]
    [HttpGet]
    public async Task<IActionResult> Create(string? search)
    {
        var vm = new SaleCreateViewModel
        {
            Search = search,
            Results = await _sales.SearchSellableAsync(search),
            Cart = GetCart(),
            MaxDiscountPercent = GetDiscountLimit()
        };

        return View(vm);
    }

    [Authorize(Roles = "Cashier")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(
        int medicineId,
        int quantity,
        string? search)
    {
        if (quantity < 1 || quantity > 100000)
        {
            TempData["Error"] = "Quantity must be at least 1.";
            return RedirectToAction(nameof(Create), new { search });
        }

        var med = await _sales.GetSellableAsync(medicineId);

        if (med == null)
        {
            TempData["Error"] =
                "That medicine is not available for sale.";

            return RedirectToAction(nameof(Create), new { search });
        }

        var cart = GetCart();

        var existing = cart.FirstOrDefault(
            c => c.MedicineId == medicineId);

        var alreadyInCart = existing?.Quantity ?? 0;
        var left = med.Stock - alreadyInCart;

        if (quantity > left)
        {
            TempData["Error"] = left <= 0
                ? $"All available stock of \"{med.Name}\" is already in the cart."
                : $"Only {left} more of \"{med.Name}\" can be added (stock {med.Stock}, in cart {alreadyInCart}).";

            return RedirectToAction(nameof(Create), new { search });
        }

        if (existing != null)
        {
            existing.Quantity += quantity;
            existing.UnitPrice = med.Price;
        }
        else
        {
            cart.Add(new CartItem
            {
                MedicineId = med.Id,
                Name = med.Name,
                UnitPrice = med.Price,
                Quantity = quantity
            });
        }

        SaveCart(cart);

        return RedirectToAction(nameof(Create), new { search });
    }

    [Authorize(Roles = "Cashier")]
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult RemoveFromCart(
        int medicineId,
        string? search)
    {
        var cart = GetCart();

        cart.RemoveAll(c => c.MedicineId == medicineId);

        SaveCart(cart);

        return RedirectToAction(nameof(Create), new { search });
    }

    [Authorize(Roles = "Cashier")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(decimal discountPercent)
    {
        var cart = GetCart();

        if (cart.Count == 0)
        {
            TempData["Error"] = "The cart is empty.";
            return RedirectToAction(nameof(Create));
        }

        if (discountPercent < 0 || discountPercent > 100)
        {
            TempData["Error"] =
                "Discount must be between 0 and 100.";

            return RedirectToAction(nameof(Create));
        }

        // Check the cashier's assigned discount limit.
        var limit = GetDiscountLimit();

        if (discountPercent > limit)
        {
            TempData["Error"] =
                $"Your discount limit is {limit:0.##}%. Lower the discount or ask a Pharmacist to raise your limit.";

            return RedirectToAction(nameof(Create));
        }

        var cashierId =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

        var lines = cart.Select(c => new SaleLine
        {
            MedicineId = c.MedicineId,
            Quantity = c.Quantity
        }).ToList();

        var result = await _sales.CompleteSaleAsync(
            cashierId,
            lines,
            discountPercent);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Create));
        }

        var soldIds = cart.Select(c => c.MedicineId).ToList();
        SaveCart(new List<CartItem>());

        // Tell any Pharmacist who is online (a failure inside never affects the sale)
        await _live.SaleCompletedAsync(result.SaleId, soldIds);

        TempData["Success"] = $"Sale completed. Invoice {result.InvoiceNumber}.";
        return RedirectToAction(nameof(Invoice), new { id = result.SaleId });
    }

    // ---------- Pharmacist + Cashier ----------

    [Authorize(Roles = "Pharmacist,Cashier")]
    [HttpGet]
    public async Task<IActionResult> Invoice(int id)
    {
        var invoice = await _sales.GetInvoiceAsync(id);

        if (invoice == null)
            return NotFound();

        return View(invoice);
    }

    [Authorize(Roles = "Pharmacist,Cashier")]
    [HttpGet]
    public async Task<IActionResult> History(
        string? search,
        DateTime? date,
        int page = 1)
    {
        var vm = new SaleHistoryViewModel
        {
            Search = search,
            Date = date,
            Sales = await _sales.GetHistoryAsync(
                search,
                date,
                page,
                HistoryPageSize)
        };

        return View(vm);
    }
}
