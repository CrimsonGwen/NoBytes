using Microsoft.AspNetCore.Mvc;
using Restaurant.Models;
using System.Diagnostics;
using System.Security.Claims;

namespace Restaurant.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private static readonly Dictionary<string, (string Controller, string Action)> RoleRoutes = new()
        {
            ["Eigenaar"] = ("Owner", "Index"),
            ["Zaalverantwoordelijke"] = ("Manager", "Index"),
            ["Kok"] = ("Kok", "Index"),
            ["Ober"] = ("Waiter", "Index"),
            ["Klant"] = ("Klant", "Index")
        };

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var route = ResolveAuthenticatedRoute(User);
                if (route is not null)
                {
                    return RedirectToAction(route.Value.Action, route.Value.Controller);
                }
            }

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private static (string Controller, string Action)? ResolveAuthenticatedRoute(ClaimsPrincipal user)
        {
            // Check roles in priority order if a user holds more than one role claim.
            foreach (var (role, route) in RoleRoutes)
            {
                if (user.IsInRole(role))
                {
                    return route;
                }
            }

            return null;
        }
    }
}
