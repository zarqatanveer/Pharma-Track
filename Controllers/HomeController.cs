using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Pharma_Track.Models;

namespace Pharma_Track.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.IsInRole("Pharmacist")) return RedirectToAction("Index", "Dashboard");
            if (User.IsInRole("Cashier")) return RedirectToAction("Create", "Sales");
            return View();
        }

       

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
