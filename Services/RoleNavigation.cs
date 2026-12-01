using System.Security.Claims;

namespace Restaurant.Services
{
    public static class RoleNavigation
    {
        private static readonly Dictionary<string, (string Controller, string Action)> RoleRoutes = new()
        {
            ["Eigenaar"] = ("Owner", "Index"),
            ["Zaalverantwoordelijke"] = ("Manager", "Index"),
            ["Kok"] = ("Kok", "Index"),
            ["Ober"] = ("Waiter", "Index"),
            ["Klant"] = ("Klant", "Index")
        };

        public static (string Controller, string Action)? GetHomeRoute(ClaimsPrincipal user)
        {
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
