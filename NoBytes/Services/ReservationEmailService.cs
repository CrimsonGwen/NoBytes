using System.Net;
using System.Globalization;

namespace Restaurant.Services
{
    public class ReservationEmailService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly EmailService _emailService;
        private readonly ILogger<ReservationEmailService> _logger;

        public ReservationEmailService(
            IUnitOfWork unitOfWork,
            EmailService emailService,
            ILogger<ReservationEmailService> logger)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<bool> VerstuurWelkomstmailAsync(
            int reservatieId)
        {
            try
            {
                var reservaties = await _unitOfWork
                    .ReservatieRepository.Find(
                        r => r.Id == reservatieId,
                        r => r.CustomUser,
                        r => r.Tijdslot);

                var reservatie = reservaties.FirstOrDefault();

                if (reservatie == null)
                    return false;

                if (reservatie.WelkomstmailVerstuurdOp != null)
                    return true;

                var klant = reservatie.CustomUser;

                if (klant == null || !klant.Actief)
                    return false;

                if (!_emailService.IsEmailGeldig(klant.Email))
                {
                    _logger.LogWarning(
                        "Welkomstmail niet verstuurd voor reservatie {Id}: ongeldig e-mailadres.",
                        reservatieId);

                    return false;
                }

                var templates = await _unitOfWork
                    .MailRepository.Find(
                        m => m.Naam == "Welkomstmail");

                var template = templates.FirstOrDefault();

                string onderwerp = template?.Onderwerp
                    ?? "Welkom bij NoBytes Restaurant";

                string bericht = template?.Body ?? @"
                    <h1>Welkom bij NoBytes Restaurant!</h1>

                    <p>Beste {Voornaam},</p>

                    <p>Bedankt voor je reservatie.</p>

                    <h2>Reservatiegegevens</h2>

                    <ul>
                        <li>Reservatienummer: {ReservatieId}</li>
                        <li>Datum: {Datum}</li>
                        <li>Tijdstip: {Tijdstip}</li>
                        <li>Aantal personen: {AantalPersonen}</li>
                    </ul>

                    <h2>Praktische informatie</h2>

                    <p>Gelieve op het afgesproken tijdstip
                    aanwezig te zijn.</p>

                    <p>Vermeld bij aankomst de naam waarop
                    je gereserveerd hebt.</p>

                    <p>Wij kijken uit naar je bezoek!</p>

                    <p>Met vriendelijke groeten,<br>
                    Het NoBytes Restaurant team</p>";

                bericht = bericht
                    .Replace(
                        "{Voornaam}",
                        WebUtility.HtmlEncode(klant.Voornaam ?? "klant"))
                    .Replace(
                        "{Achternaam}",
                        WebUtility.HtmlEncode(klant.Achternaam ?? ""))
                    .Replace(
                        "{ReservatieId}",
                        reservatie.Id.ToString())
                    .Replace(
                        "{Datum}",
                        reservatie.Datum?.ToString(
                            "dd/MM/yyyy",
                            CultureInfo.GetCultureInfo("nl-BE")) ?? "")
                    .Replace(
                        "{Tijdstip}",
                        WebUtility.HtmlEncode(
                            reservatie.Tijdslot?.Naam ?? ""))
                    .Replace(
                        "{AantalPersonen}",
                        reservatie.AantalPersonen.ToString())
                    .Replace(
                        "{RestaurantNaam}",
                        "NoBytes Restaurant");

                await _emailService.VerstuurEmailAsync(
                    klant.Email!,
                    onderwerp,
                    bericht);

                reservatie.WelkomstmailVerstuurdOp =
                    DateTime.Now;

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "Welkomstmail succesvol verstuurd voor reservatie {Id}.",
                    reservatieId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Welkomstmail voor reservatie {Id} mislukt. Wordt later opnieuw geprobeerd.",
                    reservatieId);

                return false;
            }
        }
    }
}