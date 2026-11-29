using System.Globalization;
using System.Text.Json;

namespace Restaurant.Controllers
{

    public class OrderController : Controller
    {
        private const string CartKey = "CART";
        private readonly IUnitOfWork _context;
        public OrderController(IUnitOfWork context)
        {
            _context = context;
        }


        [HttpGet]
        public async Task<IActionResult> Bestellen()
        {
            var vandaag = DateTime.Today;
            var producten = await _context.ProductRepository.GetAllAsync();

            foreach (var product in producten)
            {
                var huidigePrijs = product.PrijsProducten
                    .Where(pp =>
                        pp.DatumVanaf.HasValue &&
                        pp.DatumVanaf.Value <= vandaag)
                    .OrderByDescending(pp => pp.DatumVanaf)
                    .FirstOrDefault();

                ViewData[$"Prijs_{product.Id}"] = huidigePrijs?.Prijs;
            }

            return View(producten);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int id)
        {
            var cart = GetCart();

            // Alleen toevoegen als het product nog niet in de cart zit
            if (!cart.Contains(id))
            {
                cart.Add(id);
            }

            SaveCart(cart);

            return RedirectToAction(nameof(Cart));
        }

        [HttpGet]
        public async Task<IActionResult> Cart()
        {
            var productIds = GetCart();

            var alleProducten = await _context.ProductRepository.GetAllAsync();

            var productenInCart = alleProducten
                .Where(product => productIds.Contains(product.Id))
                .ToList();

            return View(productenInCart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(int id)
        {
            var cart = GetCart();

            cart.Remove(id);

            SaveCart(cart);

            return RedirectToAction(nameof(Cart));
        }

        private List<int> GetCart()
        {
            var cartJson = HttpContext.Session.GetString(CartKey);

            if (string.IsNullOrEmpty(cartJson))
            {
                return new List<int>();
            }

            return JsonSerializer.Deserialize<List<int>>(cartJson)
                   ?? new List<int>();
        }

        private void SaveCart(List<int> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);

            HttpContext.Session.SetString(CartKey, cartJson);
        }
    }
}
