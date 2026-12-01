using Microsoft.AspNetCore.Mvc;

namespace Restaurant.Controllers
{
    public class BestellingController : Controller
    {
        private readonly ILogger<BestellingController> _logger;
        private readonly UserManager<CustomUser> _userManager;
        private readonly SignInManager<CustomUser> _signInManager;
        private readonly IUnitOfWork _context;
        private readonly IMapper _mapper;

        public BestellingController(ILogger<BestellingController> logger, UserManager<CustomUser> userManager, SignInManager<CustomUser> signInManager, IUnitOfWork context, IMapper mapper)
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
    }
}
