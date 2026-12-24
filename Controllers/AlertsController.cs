using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Controllers;

[Authorize(Roles = "Pharmacist")]
[Route("stock-watch")]
public class AlertsController : Controller
{
    private readonly IAlertRepository _alerts;

    public AlertsController(IAlertRepository alerts)
    {
        _alerts = alerts;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _alerts.GetAlertsAsync());
    }
}
