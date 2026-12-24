using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Stock;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
public class StockController : Controller
{
    private const int PageSize = 12;
    private static readonly string[] ValidStatuses = { "available", "expiring", "expired", "empty", "all" };

    private readonly IStockRepository _stock;

    public StockController(IStockRepository stock)
    {
        _stock = stock;
    }

    public async Task<IActionResult> Index(string? search, string? status, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        status = ValidStatuses.Contains(status) ? status! : "available";

        var vm = new StockIndexViewModel
        {
            Rows = await _stock.GetPagedAsync(search, status, page, PageSize),
            Search = search,
            Status = status,
            Summary = await _stock.GetSummaryAsync()
        };
        return View(vm);
    }
}