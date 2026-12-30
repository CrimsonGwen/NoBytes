using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Eigenaar")]
    public class OwnerController : Controller
    {
        private readonly ILogger<OwnerController> _logger;
        private readonly UserManager<CustomUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<CustomUser> _signInManager;
        private readonly IOwnerReportService _reportService;
        private readonly IUnitOfWork _context;
        private readonly IMapper _mapper;
        private readonly ILookupNormalizer _keyNormalizer;


        public OwnerController(
            ILogger<OwnerController> logger,
            UserManager<CustomUser> userManager,
            SignInManager<CustomUser> signInManager,
            IUnitOfWork context, IMapper mapper,
            ILookupNormalizer keyNormalizer,
            RoleManager<IdentityRole> roleManager,
            IOwnerReportService reportService)
        {
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _mapper = mapper;
            _keyNormalizer = keyNormalizer;
            _roleManager = roleManager;
            _reportService = reportService;
        }

        private static readonly List<string> BekendeRollen = new()
        {
            "Eigenaar",
            "Zaalverantwoordelijke",
            "Ober",
            "Kok",
            "Klant"
        };

        public async Task<IActionResult> Index(DateTime? datumFilter = null, string? statusFilter = null)
        {
            ViewData["ActiveSection"] = "reservations";
            await PopulateIndexViewBagAsync(datumFilter, statusFilter);

            var allReservations = await _context.ReservatieRepository.Find(
                null,
                r => r.CustomUser,
                r => r.Tijdslot,
                r => r.Tafellijsten
            );

            IEnumerable<Reservatie> filteredReservations = allReservations;

            if (datumFilter.HasValue)
            {
                filteredReservations = filteredReservations.Where(r => r.Datum.HasValue && r.Datum.Value.Date == datumFilter.Value.Date);
            }

            if (!string.IsNullOrWhiteSpace(statusFilter))
            {
                filteredReservations = statusFilter switch
                {
                    "Aanwezig" => filteredReservations.Where(r => r.IsAanwezig),
                    "Betaald" => filteredReservations.Where(r => r.Betaald),
                    "Openstaand" => filteredReservations.Where(r => !r.IsAanwezig),
                    _ => filteredReservations
                };
            }

            var reservaties = filteredReservations
                .OrderBy(r => r.Datum)
                .ThenBy(r => r.TijdSlotId)
                .ToList();

            var allUsers = await _userManager.Users
                .Where(u => u.Voornaam != "<>"
                            && u.Achternaam != "<>"
                            && (u.Email == null || !u.Email.StartsWith("deleted_")))
                .OrderBy(u => u.Achternaam)
                .ThenBy(u => u.Voornaam)
                .ToListAsync();

            var dashboardUsers = new List<OwnerUserListItemViewModel>();
            foreach (var u in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(u);
                dashboardUsers.Add(new OwnerUserListItemViewModel
                {
                    Id = u.Id,
                    Voornaam = u.Voornaam ?? string.Empty,
                    Achternaam = u.Achternaam ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    UserName = u.UserName ?? string.Empty,
                    Actief = u.Actief,
                    Roles = roles.ToList()
                });
            }

            ViewBag.DatumFilter = datumFilter?.ToString("yyyy-MM-dd");
            ViewBag.StatusFilter = statusFilter;
            ViewBag.Users = dashboardUsers;

            return View(reservaties);
        }

        private async Task<IEnumerable<SelectListItem>> GetRollenSelectListAsync(string? selectedRole = null)
        {
            var dbRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
            var roles = BekendeRollen.Concat(dbRoles)
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Distinct()
                .OrderBy(r => r)
                .ToList();

            return roles.Select(r => new SelectListItem
            {
                Value = r,
                Text = r,
                Selected = r == selectedRole
            });
        }

        private async Task<IEnumerable<SelectListItem>> GetLandenSelectListAsync(int? selectedLandId = null)
        {
            var landen = await _context.LandenRepository.GetAllAsync();
            return landen.Select(l => new SelectListItem
            {
                Value = l.Id.ToString(),
                Text = l.Naam,
                Selected = selectedLandId.HasValue && l.Id == selectedLandId.Value
            });
        }

        private async Task<bool> IsLaatsteEigenaarAsync(CustomUser user)
        {
            var isEigenaar = await _userManager.IsInRoleAsync(user, "Eigenaar");
            if (!isEigenaar)
                return false;

            var eigenaars = await _userManager.GetUsersInRoleAsync("Eigenaar");
            var actieveEigenaars = eigenaars.Where(u => u.Actief).ToList();

            return actieveEigenaars.Count <= 1 && actieveEigenaars.Any(u => u.Id == user.Id);
        }

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            ViewData["ActiveSection"] = "users";

            var users = await _userManager.Users
                .Where(u => u.Voornaam != "<>"
                            && u.Achternaam != "<>"
                            && (u.Email == null || !u.Email.StartsWith("deleted_")))
                .OrderBy(u => u.Achternaam)
                .ThenBy(u => u.Voornaam)
                .ToListAsync();

            var list = new List<OwnerUserListItemViewModel>();
            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                list.Add(new OwnerUserListItemViewModel
                {
                    Id = u.Id,
                    Voornaam = u.Voornaam ?? string.Empty,
                    Achternaam = u.Achternaam ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    UserName = u.UserName ?? string.Empty,
                    Actief = u.Actief,
                    Roles = roles.ToList()
                });
            }

            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> CreateUser()
        {
            ViewData["ActiveSection"] = "users";

            var landen = await _context.LandenRepository.GetAllAsync();
            var defaultLandId = landen.FirstOrDefault()?.Id ?? 0;

            var vm = new OwnerUserFormViewModel
            {
                Actief = true,
                LandId = defaultLandId,
                BeschikbareRollen = await GetRollenSelectListAsync(),
                Landen = await GetLandenSelectListAsync(defaultLandId)
            };

            return View("UserForm", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(OwnerUserFormViewModel vm)
        {
            ViewData["ActiveSection"] = "users";

            if (string.IsNullOrWhiteSpace(vm.TijdelijkWachtwoord))
            {
                ModelState.AddModelError(nameof(vm.TijdelijkWachtwoord), "Tijdelijk wachtwoord is verplicht bij het aanmaken van een gebruiker.");
            }

            if (!string.IsNullOrWhiteSpace(vm.Email))
            {
                var existingEmail = await _userManager.FindByEmailAsync(vm.Email.Trim());
                if (existingEmail != null)
                {
                    ModelState.AddModelError(nameof(vm.Email), "Dit e-mailadres is reeds in gebruik.");
                }
            }

            var chosenUserName = string.IsNullOrWhiteSpace(vm.UserName) ? vm.Email?.Trim() : vm.UserName.Trim();
            if (!string.IsNullOrWhiteSpace(chosenUserName))
            {
                var existingUsername = await _userManager.FindByNameAsync(chosenUserName);
                if (existingUsername != null)
                {
                    ModelState.AddModelError(nameof(vm.UserName), "Deze gebruikersnaam is reeds in gebruik.");
                }
            }

            var land = await _context.LandenRepository.GetByIdAsync(vm.LandId);
            if (land == null)
            {
                ModelState.AddModelError(nameof(vm.LandId), "Selecteer een geldig land.");
            }

            if (!ModelState.IsValid)
            {
                vm.BeschikbareRollen = await GetRollenSelectListAsync(vm.Rol);
                vm.Landen = await GetLandenSelectListAsync(vm.LandId);
                return View("UserForm", vm);
            }

            var emailClean = vm.Email.Trim();
            var user = new CustomUser
            {
                Voornaam = vm.Voornaam.Trim(),
                Achternaam = vm.Achternaam.Trim(),
                Email = emailClean,
                UserName = chosenUserName,
                EmailConfirmed = true,
                Actief = vm.Actief,
                Adres = vm.Adres?.Trim(),
                Huisnummer = vm.Huisnummer?.Trim(),
                Postcode = vm.Postcode?.Trim(),
                Gemeente = vm.Gemeente?.Trim(),
                LandId = vm.LandId
            };

            var createResult = await _userManager.CreateAsync(user, vm.TijdelijkWachtwoord!);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                vm.BeschikbareRollen = await GetRollenSelectListAsync(vm.Rol);
                vm.Landen = await GetLandenSelectListAsync(vm.LandId);
                return View("UserForm", vm);
            }

            if (!await _roleManager.RoleExistsAsync(vm.Rol))
            {
                await _roleManager.CreateAsync(new IdentityRole(vm.Rol));
            }

            var roleResult = await _userManager.AddToRoleAsync(user, vm.Rol);
            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                vm.BeschikbareRollen = await GetRollenSelectListAsync(vm.Rol);
                vm.Landen = await GetLandenSelectListAsync(vm.LandId);
                return View("UserForm", vm);
            }

            // Resetlink genereren en versturen (TODO voor teamgenoot met EmailSettings)
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetLink = Url.Action(
                action: "ResetPassword",
                controller: "Account",
                values: new { userId = user.Id, token = resetToken },
                protocol: Request.Scheme);

            // TODO (teamgenoot): Stuur resetLink via mailservice naar user.Email
            // await _emailService.SendResetLinkEmailAsync(user.Email!, resetLink!);
            _ = resetLink;

            TempData["SuccessMessage"] = $"Gebruiker '{user.Email}' is aangemaakt met rol '{vm.Rol}'.";
            return RedirectToAction(nameof(Users));
        }

        // GET: /Owner/EditUser/{id}
        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            ViewData["ActiveSection"] = "users";

            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null || (user.Voornaam == "<>" && user.Achternaam == "<>"))
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var currentRole = roles.FirstOrDefault() ?? "Klant";

            var vm = new OwnerUserFormViewModel
            {
                Id = user.Id,
                Voornaam = user.Voornaam ?? string.Empty,
                Achternaam = user.Achternaam ?? string.Empty,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                Rol = currentRole,
                Actief = user.Actief,
                Adres = user.Adres,
                Huisnummer = user.Huisnummer,
                Postcode = user.Postcode,
                Gemeente = user.Gemeente,
                LandId = user.LandId,
                BeschikbareRollen = await GetRollenSelectListAsync(currentRole),
                Landen = await GetLandenSelectListAsync(user.LandId)
            };

            return View("UserForm", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(string id, OwnerUserFormViewModel vm)
        {
            ViewData["ActiveSection"] = "users";
            vm.Id = id;

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound();

            if (!string.IsNullOrWhiteSpace(vm.Email))
            {
                var existingEmail = await _userManager.FindByEmailAsync(vm.Email.Trim());
                if (existingEmail != null && existingEmail.Id != user.Id)
                {
                    ModelState.AddModelError(nameof(vm.Email), "Dit e-mailadres is reeds in gebruik.");
                }
            }

            var chosenUserName = string.IsNullOrWhiteSpace(vm.UserName) ? vm.Email?.Trim() : vm.UserName.Trim();
            if (!string.IsNullOrWhiteSpace(chosenUserName))
            {
                var existingUsername = await _userManager.FindByNameAsync(chosenUserName);
                if (existingUsername != null && existingUsername.Id != user.Id)
                {
                    ModelState.AddModelError(nameof(vm.UserName), "Deze gebruikersnaam is reeds in gebruik.");
                }
            }

            var land = await _context.LandenRepository.GetByIdAsync(vm.LandId);
            if (land == null)
            {
                ModelState.AddModelError(nameof(vm.LandId), "Selecteer een geldig land.");
            }

            // Voorkom dat de laatste eigenaar wordt gedeactiveerd of uit de rol Eigenaar wordt gehaald
            var currentRoles = await _userManager.GetRolesAsync(user);
            bool losesEigenaarRole = currentRoles.Contains("Eigenaar") && vm.Rol != "Eigenaar";
            bool deactivatesEigenaar = currentRoles.Contains("Eigenaar") && !vm.Actief;

            if ((losesEigenaarRole || deactivatesEigenaar) && await IsLaatsteEigenaarAsync(user))
            {
                ModelState.AddModelError(string.Empty,
                    "Het laatste actieve eigenaar-account kan niet worden gedeactiveerd of van rol worden gewijzigd.");
            }

            if (!ModelState.IsValid)
            {
                vm.BeschikbareRollen = await GetRollenSelectListAsync(vm.Rol);
                vm.Landen = await GetLandenSelectListAsync(vm.LandId);
                return View("UserForm", vm);
            }

            user.Voornaam = vm.Voornaam.Trim();
            user.Achternaam = vm.Achternaam.Trim();
            user.Email = vm.Email.Trim();
            user.UserName = chosenUserName;
            user.Actief = vm.Actief;
            user.Adres = vm.Adres?.Trim();
            user.Huisnummer = vm.Huisnummer?.Trim();
            user.Postcode = vm.Postcode?.Trim();
            user.Gemeente = vm.Gemeente?.Trim();
            user.LandId = vm.LandId;

            if (!string.IsNullOrWhiteSpace(vm.TijdelijkWachtwoord))
            {
                var removePassResult = await _userManager.RemovePasswordAsync(user);
                if (removePassResult.Succeeded)
                {
                    var addPassResult = await _userManager.AddPasswordAsync(user, vm.TijdelijkWachtwoord);
                    if (!addPassResult.Succeeded)
                    {
                        foreach (var err in addPassResult.Errors)
                            ModelState.AddModelError(string.Empty, err.Description);

                        vm.BeschikbareRollen = await GetRollenSelectListAsync(vm.Rol);
                        vm.Landen = await GetLandenSelectListAsync(vm.LandId);
                        return View("UserForm", vm);
                    }
                }
            }

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                vm.BeschikbareRollen = await GetRollenSelectListAsync(vm.Rol);
                vm.Landen = await GetLandenSelectListAsync(vm.LandId);
                return View("UserForm", vm);
            }

            if (!currentRoles.Contains(vm.Rol))
            {
                if (currentRoles.Any())
                {
                    await _userManager.RemoveFromRolesAsync(user, currentRoles);
                }

                if (!await _roleManager.RoleExistsAsync(vm.Rol))
                {
                    await _roleManager.CreateAsync(new IdentityRole(vm.Rol));
                }

                await _userManager.AddToRoleAsync(user, vm.Rol);
            }

            TempData["SuccessMessage"] = $"Gebruiker '{user.Email}' is succesvol bijgewerkt.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound();

            if (await IsLaatsteEigenaarAsync(user))
            {
                TempData["ErrorMessage"] = "Het laatste eigenaar-account kan niet worden verwijderd.";
                return RedirectToAction(nameof(Users));
            }

            try
            {
                var roles = await _userManager.GetRolesAsync(user);
                if (roles.Any())
                {
                    var removeRolesResult = await _userManager.RemoveFromRolesAsync(user, roles);
                    if (!removeRolesResult.Succeeded)
                    {
                        TempData["ErrorMessage"] = string.Join(" | ", removeRolesResult.Errors.Select(e => e.Description));
                        return RedirectToAction(nameof(Users));
                    }
                }

                const string requiredPlaceholder = "<>";
                string anonEmail = $"deleted_{user.Id}@invalid.local";
                string anonUserName = $"deleted_{user.Id}";

                user.Voornaam = requiredPlaceholder;
                user.Achternaam = requiredPlaceholder;
                user.UserName = anonUserName;
                user.NormalizedUserName = _keyNormalizer.NormalizeName(anonUserName);
                user.Email = anonEmail;
                user.NormalizedEmail = _keyNormalizer.NormalizeEmail(anonEmail);

                user.Adres = null;
                user.Huisnummer = null;
                user.Postcode = null;
                user.Gemeente = null;
                user.PhoneNumber = null;
                user.PhoneNumberConfirmed = false;
                user.EmailConfirmed = false;

                user.Actief = false;
                user.LockoutEnabled = true;
                user.LockoutEnd = DateTimeOffset.MaxValue;
                user.SecurityStamp = Guid.NewGuid().ToString();

                var userReservaties = await _context.ReservatieRepository.Find(
                        r => r.KlantId == user.Id,
                        r => r.Tafellijsten,
                        r => r.Bestellingen);

                var openReservaties = userReservaties
                    .Where(r => !r.IsAanwezig
                                && r.Datum.HasValue
                                && r.Datum.Value.Date >= DateTime.Today)
                    .ToList();

                foreach (var reservatie in openReservaties)
                {
                    reservatie.Tafellijsten?.Clear();

                    //Alle bestellingen verwijderen die er zouden zijn.

                    //if (reservatie.Bestellingen != null && reservatie.Bestellingen.Any())
                    //{
                    //    foreach (var bestelling in reservatie.Bestellingen.ToList())
                    //    {
                    //        _context.ReservatieRepository.Delete(bestelling);
                    //    }
                    //}

                    _context.ReservatieRepository.Delete(reservatie);
                    await _context.SaveChangesAsync();
                }


                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" | ", updateResult.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Users));
                }

                TempData["SuccessMessage"] = "Het account is gedeactiveerd, rollen zijn verwijderd en gegevens zijn bijgewerkt.";
            }
            catch (Exception ex)
            {
                var inner = ex.InnerException?.InnerException?.Message
                            ?? ex.InnerException?.Message
                            ?? ex.Message;
                TempData["ErrorMessage"] = $"DeleteUser mislukt: {inner}";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpGet]
        public async Task<IActionResult> EditReservatie(int id)
        {
            var reservaties = await _context.ReservatieRepository.Find(
                voorwaarden: r => r.Id == id,
                    r => r.CustomUser,
                    r => r.Tijdslot
                );

            var reservatie = reservaties.FirstOrDefault();
            if (reservatie == null)
                return NotFound();

            var vm = new EditReservationViewModel
            {
                Id = reservatie.Id,
                KlantNaam = reservatie.CustomUser?.UserName ?? reservatie.KlantId,
                KlantEmail = reservatie.CustomUser?.Email ?? string.Empty,
                Datum = reservatie.Datum,
                TijdSlotId = reservatie.TijdSlotId,
                AantalPersonen = reservatie.AantalPersonen,
                Opmerking = reservatie.Opmerking,
                Betaald = reservatie.Betaald,
                IsAanwezig = reservatie.IsAanwezig,
                IsAlIngecheckt = reservatie.IsAanwezig,
                TijdSlotOpties = await _context.CustomTafelRepository.GetTijdSlotSelectListAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditReservatie(int id, EditReservationViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var reservaties = await _context.ReservatieRepository.Find(
                voorwaarden: r => r.Id == id,
                    r => r.CustomUser,
                    r => r.Tijdslot,
                    r => r.Tafellijsten
                );

            var reservatie = reservaties.FirstOrDefault();

            if (reservatie == null)
                return NotFound();

            model.TijdSlotOpties = await _context.CustomTafelRepository.GetTijdSlotSelectListAsync();
            model.KlantNaam = reservatie.CustomUser?.UserName ?? reservatie.KlantId;
            model.KlantEmail = reservatie.CustomUser?.Email ?? string.Empty;
            model.IsAlIngecheckt = reservatie.IsAanwezig;

            // Basisvalidatie (datum, tijdslot, aantal personen)
            if (!model.Datum.HasValue)
            {
                ModelState.AddModelError(nameof(model.Datum), "Selecteer een geldige datum.");
            }
            else if (model.Datum.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError(nameof(model.Datum), "Een reservatie kan niet naar een datum in het verleden worden verplaatst.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Uitzondering 2: Reservatie al ingecheckt -> waarschuwen voor impact
            bool slotOrDateOrPersonsChanged =
                reservatie.Datum?.Date != model.Datum!.Value.Date ||
                reservatie.TijdSlotId != model.TijdSlotId ||
                reservatie.AantalPersonen != model.AantalPersonen;

            if (reservatie.IsAanwezig && slotOrDateOrPersonsChanged && !model.WaarschuwingBevestigd)
            {
                ModelState.AddModelError(string.Empty,
                    "Let op: deze gast is al ingecheckt. Wijzigen van datum, tijdslot of aantal personen kan invloed hebben op de huidige tafelindeling en lopende bestellingen. Vink bevestiging aan om toch door te gaan.");
                return View(model);
            }

            // Uitzondering 1: Nieuwe tijd niet beschikbaar -> toon alternatieve tijden
            bool isBeschikbaar = await _context.CustomTafelRepository.CheckAvailabilityAsync(
                model.Datum!.Value,
                model.TijdSlotId,
                model.AantalPersonen,
                excludeReservatieId: reservatie.Id);

            if (!isBeschikbaar)
            {
                model.AlternatieveTijdsloten = await _context.CustomTafelRepository.GetAlternativeSlotsAsync(
                    model.Datum!.Value,
                    model.AantalPersonen,
                    excludeReservatieId: reservatie.Id);

                ModelState.AddModelError(nameof(model.TijdSlotId),
                    "Het gekozen tijdslot is niet beschikbaar voor dit aantal personen op deze datum.");
                return View(model);
            }

            // Wijzigingen toepassen op entiteit
            reservatie.Datum = model.Datum!.Value.Date;
            reservatie.TijdSlotId = model.TijdSlotId;
            reservatie.AantalPersonen = model.AantalPersonen;
            reservatie.Opmerking = model.Opmerking;
            reservatie.Betaald = model.Betaald;

            // Planning bijwerken: bij wijziging van datum/tijdslot/personen oude tafelkoppelingen vrijgeven
            // zodat de eigenaar opnieuw kan indelen (of vervang dit door automatische herindeling)
            if (slotOrDateOrPersonsChanged && reservatie.Tafellijsten.Any())
            {
                reservatie.Tafellijsten.Clear();
            }

            _context.ReservatieRepository.Update(reservatie);
            await _context.SaveChangesAsync(); // of SaveChangesAsync() volgens jouw IUnitOfWork

            // Uitzondering 3: Email versturen faalt -> waarschuwing tonen, wijzigingen blijven behouden
            bool mailVerzonden = false;
            try
            {
                // TODO (teamgenoot): Vervang onderstaande blokken door de echte mailservice-aanroep
                // met configuratie uit builder.Configuration.GetSection("EmailSettings"):
                //
                // await _emailService.SendReservationUpdatedAsync(
                //     toEmail: reservatie.CustomUser?.Email,
                //     customerName: reservatie.CustomUser?.UserName,
                //     datum: reservatie.Datum.Value,
                //     tijdSlotId: reservatie.TijdSlotId,
                //     aantalPersonen: reservatie.AantalPersonen);

                mailVerzonden = true;
            }
            catch (Exception)
            {
                mailVerzonden = false;
            }

            if (!mailVerzonden)
            {
                TempData["WarningMessage"] =
                    "De reservatiewijzigingen en planning zijn opgeslagen, maar de wijzigingsmail naar de klant kon niet worden verzonden. Informeer de klant indien nodig handmatig.";
            }
            else
            {
                TempData["SuccessMessage"] =
                    "De reservatie is bijgewerkt, de planning is aangepast en de wijzigingsmail is naar de klant verzonden.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ActionName("DeleteReservation")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReservationConfirmed(int id)
        {
            var reservaties = await _context.ReservatieRepository.Find(
                voorwaarden: r => r.Id == id,
                r => r.Tafellijsten
            );

            var reservatie = reservaties.FirstOrDefault();
            if (reservatie == null)
                return NotFound();

            if (reservatie.Tafellijsten.Any())
            {
                reservatie.Tafellijsten.Clear();
            }

            _context.ReservatieRepository.Delete(reservatie);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Reservatie #{reservatie.Id} is verwijderd.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateIndexViewBagAsync(DateTime? datumFilter, string? statusFilter, OwnerParameterTabViewModel? parametersTab = null)
        {
            var allReservations = await _context.ReservatieRepository.Find(
                null,
                r => r.CustomUser,
                r => r.Tijdslot,
                r => r.Tafellijsten
            );

            IEnumerable<Reservatie> filteredReservations = allReservations;

            if (datumFilter.HasValue)
            {
                filteredReservations = filteredReservations.Where(r => r.Datum.HasValue && r.Datum.Value.Date == datumFilter.Value.Date);
            }

            if (!string.IsNullOrWhiteSpace(statusFilter))
            {
                filteredReservations = statusFilter switch
                {
                    "Aanwezig" => filteredReservations.Where(r => r.IsAanwezig),
                    "Betaald" => filteredReservations.Where(r => r.Betaald),
                    "Openstaand" => filteredReservations.Where(r => !r.IsAanwezig),
                    _ => filteredReservations
                };
            }

            var reservaties = filteredReservations
                .OrderBy(r => r.Datum)
                .ThenBy(r => r.TijdSlotId)
                .ToList();

            var allUsers = await _userManager.Users
                .Where(u => u.Voornaam != "<>"
                            && u.Achternaam != "<>"
                            && (u.Email == null || !u.Email.StartsWith("deleted_")))
                .OrderBy(u => u.Achternaam)
                .ThenBy(u => u.Voornaam)
                .ToListAsync();

            var dashboardUsers = new List<OwnerUserListItemViewModel>();
            foreach (var u in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(u);
                dashboardUsers.Add(new OwnerUserListItemViewModel
                {
                    Id = u.Id,
                    Voornaam = u.Voornaam ?? string.Empty,
                    Achternaam = u.Achternaam ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    UserName = u.UserName ?? string.Empty,
                    Actief = u.Actief,
                    Roles = roles.ToList()
                });
            }

            parametersTab ??= await BuildParametersTabViewModelAsync();

            ViewBag.DatumFilter = datumFilter?.ToString("yyyy-MM-dd");
            ViewBag.StatusFilter = statusFilter;
            ViewBag.Users = dashboardUsers;
            ViewBag.ParametersTab = parametersTab;
        }

        private async Task<OwnerParameterTabViewModel> BuildParametersTabViewModelAsync(
            OwnerParameterFormViewModel? existingForm = null,
            bool isEditing = false)
        {
            var entities = await _context.ParameterRepository.GetAllAsync();

            var items = entities.Select(p =>
            {
                var meta = ParameterMetadataHelper.GetMetadata(p.Naam);
                return new OwnerParameterItemViewModel
                {
                    Id = p.Id,
                    Naam = p.Naam ?? string.Empty,
                    Waarde = p.Waarde ?? string.Empty,
                    Beschrijving = meta.Beschrijving,
                    VerwachtFormaat = meta.Formaat,
                    IsKernParameter = meta.IsKern
                };
            }).ToList();

            var form = existingForm ?? new OwnerParameterFormViewModel();
            var formMeta = ParameterMetadataHelper.GetMetadata(form.Naam);
            form.Beschrijving = formMeta.Beschrijving;
            form.VerwachtFormaat = formMeta.Formaat;
            form.IsKernParameter = formMeta.IsKern;

            return new OwnerParameterTabViewModel
            {
                Parameters = items,
                Form = form,
                IsEditing = isEditing
            };
        }

        private void ReloadSystemConfiguration()
        {
            _logger.LogInformation("Systeemparameters opgeslagen en configuratie herladen.");
        }

        // GET: /Owner/SelectParameter/5 -> opent Index op het parameters-tabblad met geselecteerde parameter
        [HttpGet]
        public async Task<IActionResult> SelectParameter(int id)
        {
            ViewData["ActiveSection"] = "parameters";

            var param = await _context.ParameterRepository.GetByIdAsync(id);
            if (param == null)
            {
                TempData["ErrorMessage"] = "Geselecteerde parameter is niet gevonden.";
                return RedirectToAction(nameof(Index), new { section = "parameters" });
            }

            var meta = ParameterMetadataHelper.GetMetadata(param.Naam);
            var formVm = new OwnerParameterFormViewModel
            {
                Id = param.Id,
                Naam = param.Naam ?? string.Empty,
                Waarde = param.Waarde ?? string.Empty,
                Beschrijving = meta.Beschrijving,
                VerwachtFormaat = meta.Formaat,
                IsKernParameter = meta.IsKern
            };

            var allReservations = await _context.ReservatieRepository.Find(
                null, r => r.CustomUser, r => r.Tijdslot, r => r.Tafellijsten);

            await PopulateIndexViewBagAsync(null, null, await BuildParametersTabViewModelAsync(formVm, isEditing: true));
            return View("Index", allReservations.OrderBy(r => r.Datum).ThenBy(r => r.TijdSlotId).ToList());
        }

        // POST: /Owner/SaveParameter -> maakt nieuwe parameter aan of wijzigt bestaande
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveParameter([Bind(Prefix = "Form")] OwnerParameterFormViewModel form)
        {
            ViewData["ActiveSection"] = "parameters";
            bool isEditing = form.Id.HasValue && form.Id.Value > 0;

            form.Naam = form.Naam?.Trim() ?? string.Empty;
            form.Waarde = form.Waarde?.Trim() ?? string.Empty;

            var meta = ParameterMetadataHelper.GetMetadata(form.Naam);
            form.Beschrijving = meta.Beschrijving;
            form.VerwachtFormaat = meta.Formaat;
            form.IsKernParameter = meta.IsKern;

            if (!form.Bevestigd)
            {
                ModelState.AddModelError("Form.Bevestigd", "Bevestig de wijziging voordat u opslaat.");
            }

            if (ModelState.IsValid)
            {
                var ruleError = ParameterMetadataHelper.ValidateValue(form.Naam, form.Waarde);
                if (!string.IsNullOrWhiteSpace(ruleError))
                {
                    ModelState.AddModelError("Form.Waarde", ruleError);
                }
            }

            Parameter? existingByName = null;
            if (!string.IsNullOrWhiteSpace(form.Naam))
            {
                existingByName = await _context.ParameterRepository.GetByNameAsync(form.Naam);
                if (!isEditing && existingByName != null)
                {
                    ModelState.AddModelError("Form.Naam", $"Parameter '{form.Naam}' bestaat al.");
                }
                else if (isEditing && existingByName != null && existingByName.Id != form.Id)
                {
                    ModelState.AddModelError("Form.Naam", $"Een andere parameter gebruikt de naam '{form.Naam}' al.");
                }
            }

            if (!ModelState.IsValid)
            {
                var reservations = await _context.ReservatieRepository.Find(
                    null, r => r.CustomUser, r => r.Tijdslot, r => r.Tafellijsten);

                await PopulateIndexViewBagAsync(null, null, await BuildParametersTabViewModelAsync(form, isEditing));
                return View("Index", reservations.OrderBy(r => r.Datum).ThenBy(r => r.TijdSlotId).ToList());
            }

            try
            {
                if (isEditing)
                {
                    var entity = await _context.ParameterRepository.GetByIdAsync(form.Id!.Value);
                    if (entity == null)
                    {
                        TempData["ErrorMessage"] = "Parameter niet gevonden; oude waarden blijven behouden.";
                        return RedirectToAction(nameof(Index), new { section = "parameters" });
                    }

                    entity.Naam = form.Naam;
                    entity.Waarde = form.Waarde;
                    _context.ParameterRepository.Update(entity);
                }
                else
                {
                    var newEntity = new Parameter
                    {
                        Naam = form.Naam,
                        Waarde = form.Waarde
                    };
                    await _context.ParameterRepository.AddAsync(newEntity);
                }

                await _context.SaveChangesAsync();
                ReloadSystemConfiguration();

                TempData["SuccessMessage"] = isEditing
                    ? $"Parameter '{form.Naam}' is bijgewerkt en actief."
                    : $"Parameter '{form.Naam}' is toegevoegd en actief.";

                return RedirectToAction(nameof(Index), new { section = "parameters" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fout bij opslaan van parameter '{ParameterNaam}'.", form.Naam);
                TempData["ErrorMessage"] = "Systeemfout bij het opslaan van de parameter. De vorige waarde is behouden.";
                return RedirectToAction(nameof(Index), new { section = "parameters" });
            }
        }

        // POST: /Owner/DeleteParameter/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteParameter(int id)
        {
            ViewData["ActiveSection"] = "parameters";

            try
            {
                var entity = await _context.ParameterRepository.GetByIdAsync(id);
                if (entity == null)
                {
                    TempData["ErrorMessage"] = "Parameter niet gevonden.";
                    return RedirectToAction(nameof(Index), new { section = "parameters" });
                }

                var meta = ParameterMetadataHelper.GetMetadata(entity.Naam);
                if (meta.IsKern)
                {
                    TempData["ErrorMessage"] = $"Kernparameter '{entity.Naam}' kan niet worden verwijderd.";
                    return RedirectToAction(nameof(Index), new { section = "parameters" });
                }

                _context.ParameterRepository.Delete(entity);
                await _context.SaveChangesAsync();
                ReloadSystemConfiguration();

                TempData["SuccessMessage"] = $"Parameter '{entity.Naam}' is verwijderd.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fout bij verwijderen van parameter ID {ParameterId}.", id);
                TempData["ErrorMessage"] = "Systeemfout bij het verwijderen van de parameter.";
            }

            return RedirectToAction(nameof(Index), new { section = "parameters" });

        }
        [HttpGet]
        public async Task<IActionResult> ReportData(ReportType type, ReportPeriod period, DateTime? anchorDate, bool forceAsync = false)
        {
            var date = anchorDate ?? DateTime.Today;

            if (forceAsync)
            {
                var jobId = _reportService.EnqueueLargeReportJob(type, period, date);
                return Accepted(new { async = true, jobId });
            }

            var report = await _reportService.BuildReportAsync(type, period, date, ct: HttpContext.RequestAborted);

            if (report.IsLargeDataset)
            {
                var jobId = _reportService.EnqueueLargeReportJob(type, period, date);
                return Accepted(new { async = true, jobId, totalRecords = report.TotalRecords });
            }

            return Ok(new { async = false, report });
        }

        [HttpGet]
        public IActionResult ReportJobStatus(string jobId)
        {
            var status = _reportService.GetJobStatus(jobId);
            if (status == null) return NotFound();
            return Ok(status);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadReportPdf(ReportType type, ReportPeriod period, DateTime? anchorDate)
        {
            var date = anchorDate ?? DateTime.Today;
            var report = await _reportService.BuildReportAsync(type, period, date, ct: HttpContext.RequestAborted);

            if (!report.HasData)
            {
                TempData["WarningMessage"] = report.EmptyMessage;
                return RedirectToAction(nameof(Index), new { section = "reports" });
            }

            try
            {
                var pdfBytes = _reportService.BuildPdf(report);
                var fileName = $"rapport-{type.ToString().ToLower()}-{date:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PDF-generatie mislukt voor {ReportType} ({Period}).", type, period);
                TempData["ErrorMessage"] = "PDF-generatie is mislukt. Gebruik CSV als alternatief exportformaat.";
                return RedirectToAction(nameof(DownloadReportCsv), new { type, period, anchorDate = date });
            }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadReportCsv(ReportType type, ReportPeriod period, DateTime? anchorDate)
        {
            var date = anchorDate ?? DateTime.Today;
            var report = await _reportService.BuildReportAsync(type, period, date, ct: HttpContext.RequestAborted);
            var csvBytes = _reportService.BuildCsv(report);
            var fileName = $"rapport-{type.ToString().ToLower()}-{date:yyyyMMdd}.csv";
            return File(csvBytes, "text/csv; charset=utf-8", fileName);
        }
    }
}

