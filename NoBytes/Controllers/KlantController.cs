using System.Text.Json;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Klant")]
    public class KlantController : Controller
    {
        private const string CartSessionKey = "CART";
        private readonly ILogger<ReservationController> _logger;
        private readonly UserManager<CustomUser> _userManager;
        private readonly SignInManager<CustomUser> _signInManager;
        private readonly IUnitOfWork _context;
        private readonly IMapper _mapper;

        public KlantController(ILogger<ReservationController> logger, UserManager<CustomUser> userManager, SignInManager<CustomUser> signInManager, IUnitOfWork context, IMapper mapper)
        {
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _mapper = mapper;
        }
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> Bestelling()
        {
            var producten = await _context.ProductRepository.GetAllAsync();
            var model = new List<ProductPrijzenViewModel>();

            foreach (var product in producten)
            {
                var huidigePrijs = await _context.ProductRepository.GetCurrentPriceAsync(product.Id);

                model.Add(new ProductPrijzenViewModel
                {
                    Id = product.Id,
                    Naam = product.Naam,
                    Beschrijving = product.Beschrijving,
                    AllergenenInfo = product.AllergenenInfo,
                    HuidigePrijs = huidigePrijs
                });
            }

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Winkelwagen tonen
        public async Task<IActionResult> Cart()
        {
            var productIds = GetCart();

            if (productIds.Count == 0)
            {
                return View(new List<Product>());
            }

            var producten = await _context.ProductRepository.GetActiveAsync();
            return View(producten);
        }

        // Product aan winkelwagen toevoegen
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddToCart(int id)
        {
            var cart = GetCart();

            if (!cart.Contains(id))
            {
                cart.Add(id);
            }

            SaveCart(cart);

            return RedirectToAction(nameof(Bestelling));
        }

        // Product uit winkelwagen verwijderen
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(int id)
        {
            var cart = GetCart();

            cart.Remove(id);

            SaveCart(cart);

            return RedirectToAction(nameof(Bestelling));
        }

        // De winkelwagen uit Session lezen
        private List<int> GetCart()
        {
            var cartJson = HttpContext.Session.GetString(CartSessionKey);

            if (string.IsNullOrEmpty(cartJson))
            {
                return new List<int>();
            }

            try
            {
                var cart = JsonSerializer.Deserialize<List<int>>(cartJson);

                return cart ?? new List<int>();
            }
            catch (JsonException)
            {
                return new List<int>();
            }
        }

        // De winkelwagen opslaan in Session
        private void SaveCart(List<int> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);

            HttpContext.Session.SetString(CartSessionKey, cartJson);
        }

        private async Task LoadLandenAsync(
            ManageAccountViewModel vm)
        {
            var landen = await _context.LandenRepository
                .GetAllAsync();

            vm.Landen = landen.Select(l => new SelectListItem
            {
                Value = l.Id.ToString(),
                Text = l.Naam
            });
        }
    }
}