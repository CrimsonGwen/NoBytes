using System.Globalization;
using System.Text.Json;

namespace Restaurant.Controllers
{

    public class OrderController : Controller
    {
        
        private readonly ILogger<OrderController> _logger;
        private readonly UserManager<CustomUser> _userManager;
        private readonly SignInManager<CustomUser> _signInManager;
        private readonly IUnitOfWork _context;
        private readonly IMapper _mapper;
        private readonly PrijsProduct _prijsProduct;
        public OrderController(ILogger<OrderController> logger, UserManager<CustomUser> userManager, SignInManager<CustomUser> signInManager, IUnitOfWork context, IMapper mapper)
        {
            _context = context;
        }


        [HttpGet]
        public async Task<IActionResult> Bestellen()
        {
            if (!_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Login", "Account");
            }

            //var producten = new OrderViewModel
            //{
            //    Producten = await _context.ProductRepository.GetAllProductsAsync(),

            //};

            return View();
        }

    }
}
