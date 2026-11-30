using Microsoft.AspNetCore.Mvc;

namespace Restaurant.Controllers
{
    public class KlantController : Controller
    {
        private readonly ProductRepository _productService;

        public KlantController(ProductRepository productService)
        {
            _productService = productService;
        }
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> Bestelling()
        {
            var producten = await _productService.GetAllProductsAsync();
            return View(producten);
        }
        [HttpGet]
        public IActionResult Afrekenen()
        {
            return View();
        }
    }
}
