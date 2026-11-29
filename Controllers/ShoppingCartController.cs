using Microsoft.AspNetCore.Mvc;
using Restaurant.Services;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    public class ShoppingCartController : Controller
    {
        private readonly ShoppingCartService _shoppingCartService;
        private readonly ProductService _productService;
        private readonly SignInManager<CustomUser> _signInManager;

        public ShoppingCartController(ShoppingCartService shoppingCartService, ProductService productService, SignInManager<CustomUser> signInManager)
        {
            _shoppingCartService = shoppingCartService;
            _productService = productService;
            _signInManager = signInManager;
        }
        public IActionResult Bestellen()
        {
            if (!_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Login", "Account");
            }

            return View(_shoppingCartService.GetCart());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddToCart(int productId)
        {
            var product = _productService.GetProductByIdAsync(productId);
            if (product == null)
            {
                return NotFound();
            }
            var cartItem = new ShoppingCart
            {
                ProductId = product.Id,
                Naam = "Koffie",
                Quantity = 1
            };
            _shoppingCartService.AddToCart(cartItem);
            TempData["SuccessMessage"] = "Product is toegevoegd aan uw bestelling.";
            return RedirectToAction("Index", "Klant");


        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Increase(int productId)
        {
            _shoppingCartService.IncreaseQuantity(productId);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Decrease(int productId)
        {
            _shoppingCartService.DecreaseQuantity(productId);
            return RedirectToAction(nameof(Index));

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            _shoppingCartService.RemoveFromCart(productId);
            return RedirectToAction(nameof(Index));
        }
    }
}
