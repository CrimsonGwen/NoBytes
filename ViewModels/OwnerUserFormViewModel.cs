namespace Restaurant.ViewModels
{
    public class OwnerUserFormViewModel
    {
        public string? Id { get; set; }

        public bool IsEdit => !string.IsNullOrWhiteSpace(Id);

        [Required(ErrorMessage = "Voornaam is verplicht.")]
        public string Voornaam { get; set; } = string.Empty;

        [Required(ErrorMessage = "Achternaam is verplicht.")]
        public string Achternaam { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-mailadres is verplicht.")]
        [EmailAddress(ErrorMessage = "Ongeldig e-mailadres.")]
        public string Email { get; set; } = string.Empty;

        // Gebruikersnaam wordt bij aanmaken standaard gelijk gezet aan Email indien leeg
        public string? UserName { get; set; }

        // Alleen verplicht bij het aanmaken van een nieuwe gebruiker
        public string? TijdelijkWachtwoord { get; set; }

        [Required(ErrorMessage = "Rol is verplicht.")]
        public string Rol { get; set; } = string.Empty;

        public bool Actief { get; set; } = true;

        public string? Adres { get; set; }
        public string? Huisnummer { get; set; }
        public string? Postcode { get; set; }
        public string? Gemeente { get; set; }

        [Required(ErrorMessage = "Land is verplicht.")]
        public int LandId { get; set; }

        public IEnumerable<SelectListItem> BeschikbareRollen { get; set; } = Enumerable.Empty<SelectListItem>();
        public IEnumerable<SelectListItem> Landen { get; set; } = Enumerable.Empty<SelectListItem>();
    }
}
