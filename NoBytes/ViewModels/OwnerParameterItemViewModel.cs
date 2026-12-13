namespace Restaurant.ViewModels
{
    public class OwnerParameterItemViewModel
    {
        public int Id { get; set; }
        public string Naam { get; set; } = string.Empty;
        public string Waarde { get; set; } = string.Empty;
        public string Beschrijving { get; set; } = string.Empty;
        public string VerwachtFormaat { get; set; } = string.Empty;
        public bool IsKernParameter { get; set; }
    }
}
