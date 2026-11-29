using System.ComponentModel.DataAnnotations;
namespace Restaurant.ViewModels

{
    public class OrderViewModel
    {
        public string Naam { get; set; } = string.Empty;
        public string Beschrijving { get; set; } = string.Empty;
        public string AllergenenInfo { get; set; } = string.Empty;
        public int PrijsId { get; set; }
        public IEnumerable<PrijsProduct> PrijsProducten { get; set; } = new List<PrijsProduct>();
        public List<double> Prijs { get; set; } = new();


    }
}
