namespace Restaurant.ViewModels
{
    public enum ReportType
    {
        Reservations = 1,
        Revenue = 2,
        Feedback = 3
    }

    public enum ReportPeriod
    {
        Day = 1,
        Week = 2,
        Month = 3
    }

    public class OwnerReportFilterViewModel
    {
        [Display(Name = "Rapporttype")]
        public ReportType Type { get; set; } = ReportType.Reservations;

        [Display(Name = "Periode")]
        public ReportPeriod Period { get; set; } = ReportPeriod.Week;

        [DataType(DataType.Date)]
        [Display(Name = "Referentiedatum")]
        public DateTime AnchorDate { get; set; } = DateTime.Today;
    }

    public class ReportChartPointViewModel
    {
        public string Label { get; set; } = string.Empty;
        public decimal PrimaryValue { get; set; }
        public decimal SecondaryValue { get; set; }
    }

    public class ReportTableRowViewModel
    {
        public string PeriodLabel { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    public class OwnerReportViewModel
    {
        public ReportType Type { get; set; }
        public ReportPeriod Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.Now;

        public bool HasData { get; set; }
        public bool IsLargeDataset { get; set; }
        public int TotalRecords { get; set; }

        public string EmptyMessage { get; set; } = "Geen data beschikbaar voor de geselecteerde periode.";
        public string? ExportErrorMessage { get; set; }

        public Dictionary<string, string> Kpis { get; set; } = new();
        public List<ReportChartPointViewModel> ChartPoints { get; set; } = new();
        public List<ReportTableRowViewModel> Rows { get; set; } = new();
    }

    public class ReportJobStatusViewModel
    {
        public string JobId { get; set; } = string.Empty;
        public int ProgressPercent { get; set; }
        public string Status { get; set; } = "Pending"; // Pending | Processing | Completed | Failed
        public string? Message { get; set; }
        public OwnerReportViewModel? Report { get; set; }
    }
}
