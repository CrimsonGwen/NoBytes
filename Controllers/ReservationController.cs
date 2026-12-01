using Restaurant.Services;

namespace Restaurant.Controllers
{
    public class ReservationController : Controller
    {
        private readonly ILogger<ReservationController> _logger;
        private readonly UserManager<CustomUser> _userManager;
        private readonly SignInManager<CustomUser> _signInManager;
        private readonly IUnitOfWork _context;
        private readonly IMapper _mapper;
        private readonly ReservationEmailService _reservationEmailService;

        public ReservationController(
            ILogger<ReservationController> logger,
            UserManager<CustomUser> userManager,
            SignInManager<CustomUser> signInManager,
            IUnitOfWork context,
            IMapper mapper,
            ReservationEmailService reservationEmailService)
        {
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _mapper = mapper;
            _reservationEmailService = reservationEmailService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Login", "Account");
            }

            var model = new ReservationViewModel
            {
                BeschikbareTijdSloten = await _context
                    .CustomTafelRepository
                    .GetTijdSlotSelectListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            ReservationViewModel model)
        {
            // Controleren of de gebruiker ingelogd is.
            if (!_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Login", "Account");
            }

            model.BeschikbareTijdSloten = await _context
                .CustomTafelRepository
                .GetTijdSlotSelectListAsync();

            // Formuliervalidatie.
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Controleren of de datum geldig is.
            if (model.Date.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    "Date",
                    "De gekozen datum kan niet in het verleden liggen.");

                return View(model);
            }

            // Beschikbaarheid controleren via de repository.
            bool isAvailable = await _context
                .CustomTafelRepository
                .CheckAvailabilityAsync(
                    model.Date,
                    model.TijdSlotId,
                    model.Persons);

            if (!isAvailable)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Geen tafels beschikbaar voor dit tijdslot op deze datum.");

                model.AlternativeSlots = await _context
                    .CustomTafelRepository
                    .GetAlternativeSlotsAsync(
                        model.Date,
                        model.Persons);

                return View(model);
            }

            Reservatie reservatie;

            try
            {
                var currentUser =
                    await _userManager.GetUserAsync(User);

                if (currentUser == null || !currentUser.Actief)
                {
                    return RedirectToAction("Login", "Account");
                }

                // AutoMapper gebruiken.
                reservatie = _mapper.Map<Reservatie>(model);

                reservatie.KlantId = currentUser.Id;
                reservatie.Betaald = false;
                reservatie.IsAanwezig = false;
                reservatie.WelkomstmailVerstuurdOp = null;

                // Reservatie opslaan via UnitOfWork.
                await _context.ReservatieRepository
                    .AddAsync(reservatie);

                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Reservatie {ReservatieId} succesvol opgeslagen.",
                    reservatie.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Systeemfout bij het opslaan van een reservatie.");

                ModelState.AddModelError(
                    string.Empty,
                    "Er is een systeemfout opgetreden bij het opslaan. Probeer het opnieuw.");

                return View(model);
            }

            // Welkomstmail versturen nadat de reservatie is opgeslagen.
            // Een mailfout mag de reservatie niet blokkeren.
            try
            {
                bool mailVerstuurd = await _reservationEmailService
                    .VerstuurWelkomstmailAsync(reservatie.Id);

                if (mailVerstuurd)
                {
                    _logger.LogInformation(
                        "Welkomstmail voor reservatie {ReservatieId} verzonden.",
                        reservatie.Id);

                    TempData["EmailMelding"] =
                        "Je reservatie is opgeslagen en de welkomstmail is verstuurd.";
                }
                else
                {
                    _logger.LogWarning(
                        "Welkomstmail voor reservatie {ReservatieId} niet verzonden.",
                        reservatie.Id);

                    TempData["EmailMelding"] =
                        "Je reservatie is opgeslagen. De welkomstmail kon nog niet worden verstuurd.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Fout bij het versturen van de welkomstmail voor reservatie {ReservatieId}.",
                    reservatie.Id);

                TempData["EmailMelding"] =
                    "Je reservatie is opgeslagen. De welkomstmail kon nog niet worden verstuurd.";
            }

            // Redirect naar het accountprofiel.
            return RedirectToAction(
                "Profile",
                "Account",
                new { success = "reservation_created" });
        }
    }
}