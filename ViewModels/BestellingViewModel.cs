namespace Restaurant.ViewModels
{
    public class BestellingViewModel
    {
        public int Id { get; set; }
        public int ReservatieId { get; set; }
        public int ProductId { get; set; }
        public int Aantal { get; set; }
        public string opmerking { get; set; } = string.Empty;
        public DateTime Datum { get; set; } = DateTime.Now;
        public int status { get; set; } = 0;
    }
}
