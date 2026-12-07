namespace Restaurant.ViewModels
{
    public class ProductPrijzenViewModel
    {
        public int Id { get; set; }
        public string Naam { get; set; } = string.Empty;
        public string? Beschrijving { get; set; }
        public string? AllergenenInfo { get; set; }
        public decimal? HuidigePrijs { get; set; }
    }
}
