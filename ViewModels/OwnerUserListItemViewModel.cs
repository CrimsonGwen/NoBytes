namespace Restaurant.ViewModels
{
    public class OwnerUserListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Voornaam { get; set; } = string.Empty;
        public string Achternaam { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public bool Actief { get; set; }
        public List<string> Roles { get; set; } = new();
    }
}
