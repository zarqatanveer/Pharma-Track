using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma_Track.Repositories.Interfaces;
using Pharma_Track.ViewModels.Dashboard;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
public class DashboardController : Controller
{
    private readonly IDashboardRepository _dashboard;
    private readonly IAlertRepository _alerts;

    public DashboardController(IDashboardRepository dashboard, IAlertRepository alerts)
    {
        _dashboard = dashboard;
        _alerts = alerts;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel
        {
            Summary = await _dashboard.GetSummaryAsync(),
            Alerts = await _alerts.GetAlertsAsync()
        };
        return View(vm);
    }
}
