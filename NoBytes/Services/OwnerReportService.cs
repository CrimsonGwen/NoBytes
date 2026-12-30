using System.Collections.Concurrent;

namespace Restaurant.Services
{
    public class OwnerReportService:IOwnerReportService
    {
        private const int LargeDatasetThreshold = 250;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ConcurrentDictionary<string, ReportJobStatusViewModel> _jobs = new();

        public OwnerReportService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public static (DateTime Start, DateTime End) GetRange(ReportPeriod period, DateTime anchorDate)
        {
            var d = anchorDate.Date;
            return period switch
            {
                ReportPeriod.Day => (d, d),
                ReportPeriod.Week => (
                    d.AddDays(-(int)(d.DayOfWeek == DayOfWeek.Sunday ? 6 : (int)d.DayOfWeek - 1)),
                    d.AddDays(-(int)(d.DayOfWeek == DayOfWeek.Sunday ? 6 : (int)d.DayOfWeek - 1)).AddDays(6)
                ),
                ReportPeriod.Month => (
                    new DateTime(d.Year, d.Month, 1),
                    new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month))
                ),
                _ => (d, d)
            };
        }

        public async Task<OwnerReportViewModel> BuildReportAsync(
            ReportType type,
            ReportPeriod period,
            DateTime anchorDate,
            IProgress<int>? progress = null,
            CancellationToken ct = default)
        {
            using var scope = _scopeFactory.CreateScope();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var (start, end) = GetRange(period, anchorDate);
            progress?.Report(15);

            var vm = new OwnerReportViewModel
            {
                Type = type,
                Period = period,
                StartDate = start,
                EndDate = end,
                GeneratedAt = DateTime.Now
            };

            switch (type)
            {
                case ReportType.Reservations:
                    await PopulateReservationsAsync(uow, vm, start, end, progress, ct);
                    break;
                case ReportType.Revenue:
                    await PopulateRevenueAsync(uow, vm, start, end, progress, ct);
                    break;
                case ReportType.Feedback:
                    await PopulateFeedbackAsync(uow, vm, start, end, progress, ct);
                    break;
            }

            progress?.Report(100);
            return vm;
        }

        private static async Task PopulateReservationsAsync(
            IUnitOfWork uow,
            OwnerReportViewModel vm,
            DateTime start,
            DateTime end,
            IProgress<int>? progress,
            CancellationToken ct)
        {
            var items = (await uow.ReservatieRepository.Find(
                r => r.Datum.HasValue && r.Datum.Value.Date >= start && r.Datum.Value.Date <= end,
                r => r.Tijdslot)).ToList();

            ct.ThrowIfCancellationRequested();
            progress?.Report(50);

            vm.TotalRecords = items.Count;
            vm.IsLargeDataset = items.Count >= LargeDatasetThreshold;
            vm.HasData = items.Count > 0;
            if (!vm.HasData) return;

            var grouped = items
                .GroupBy(r => r.Datum!.Value.Date)
                .OrderBy(g => g.Key)
                .ToList();

            foreach (var g in grouped)
            {
                var guests = g.Sum(x => x.AantalPersonen);
                var present = g.Count(x => x.IsAanwezig);
                vm.ChartPoints.Add(new ReportChartPointViewModel
                {
                    Label = g.Key.ToString("dd-MM"),
                    PrimaryValue = g.Count(),
                    SecondaryValue = guests
                });
                vm.Rows.Add(new ReportTableRowViewModel
                {
                    PeriodLabel = g.Key.ToString("dd-MM-yyyy"),
                    Category = "Reservaties",
                    Count = g.Count(),
                    Amount = guests,
                    Notes = $"{present} aanwezig, {g.Count(x => x.Betaald)} betaald"
                });
            }

            vm.Kpis["Totaal reservaties"] = items.Count.ToString();
            vm.Kpis["Totaal gasten"] = items.Sum(x => x.AantalPersonen).ToString();
            vm.Kpis["Aanwezigheidsgraad"] = $"{(items.Count(x => x.IsAanwezig) * 100.0 / items.Count):0.0}%";
        }

        private static async Task PopulateRevenueAsync(
            IUnitOfWork uow,
            OwnerReportViewModel vm,
            DateTime start,
            DateTime end,
            IProgress<int>? progress,
            CancellationToken ct)
        {
            var items = (await uow.ReservatieRepository.Find(
                r => r.Datum.HasValue && r.Datum.Value.Date >= start && r.Datum.Value.Date <= end && r.Betaald)).ToList();

            ct.ThrowIfCancellationRequested();
            progress?.Report(50);

            vm.TotalRecords = items.Count;
            vm.IsLargeDataset = items.Count >= LargeDatasetThreshold;
            vm.HasData = items.Count > 0;
            if (!vm.HasData) return;

            // Vervang Amount-berekening door je eigen factuur-/bestellingsbedrag indien aanwezig
            var grouped = items.GroupBy(r => r.Datum!.Value.Date).OrderBy(g => g.Key).ToList();
            decimal total = 0m;

            foreach (var g in grouped)
            {
                decimal dayAmount = g.Sum(x => (decimal)x.AantalPersonen);
                total += dayAmount;
                vm.ChartPoints.Add(new ReportChartPointViewModel
                {
                    Label = g.Key.ToString("dd-MM"),
                    PrimaryValue = dayAmount
                });
                vm.Rows.Add(new ReportTableRowViewModel
                {
                    PeriodLabel = g.Key.ToString("dd-MM-yyyy"),
                    Category = "Betaalde reservaties",
                    Count = g.Count(),
                    Amount = dayAmount,
                    Notes = "Controleer bedragkoppeling op Bestelling/Factuur"
                });
            }

            vm.Kpis["Betaalde boekingen"] = items.Count.ToString();
            vm.Kpis["Indicatieve waarde"] = total.ToString("0.00");
        }

        private static async Task PopulateFeedbackAsync(
            IUnitOfWork uow,
            OwnerReportViewModel vm,
            DateTime start,
            DateTime end,
            IProgress<int>? progress,
            CancellationToken ct)
        {
            // Koppel aan je Feedback/Enquête-repository zodra aanwezig in IUnitOfWork
            var notedItems = (await uow.ReservatieRepository.Find(
                r => r.Datum.HasValue && r.Datum.Value.Date >= start && r.Datum.Value.Date <= end
                     && !string.IsNullOrWhiteSpace(r.Opmerking))).ToList();

            ct.ThrowIfCancellationRequested();
            progress?.Report(50);

            vm.TotalRecords = notedItems.Count;
            vm.IsLargeDataset = notedItems.Count >= LargeDatasetThreshold;
            vm.HasData = notedItems.Count > 0;
            if (!vm.HasData) return;

            var grouped = notedItems.GroupBy(r => r.Datum!.Value.Date).OrderBy(g => g.Key).ToList();
            foreach (var g in grouped)
            {
                vm.ChartPoints.Add(new ReportChartPointViewModel
                {
                    Label = g.Key.ToString("dd-MM"),
                    PrimaryValue = g.Count()
                });
                vm.Rows.Add(new ReportTableRowViewModel
                {
                    PeriodLabel = g.Key.ToString("dd-MM-yyyy"),
                    Category = "Feedback / Opmerkingen",
                    Count = g.Count(),
                    Amount = 0,
                    Notes = string.Join(" | ", g.Select(x => x.Opmerking).Take(3))
                });
            }

            vm.Kpis["Aantal reacties"] = notedItems.Count.ToString();
        }

        public string EnqueueLargeReportJob(ReportType type, ReportPeriod period, DateTime anchorDate)
        {
            var jobId = Guid.NewGuid().ToString("N");
            var status = new ReportJobStatusViewModel
            {
                JobId = jobId,
                ProgressPercent = 5,
                Status = "Processing",
                Message = "Grote dataset wordt asynchroon verwerkt..."
            };
            _jobs[jobId] = status;

            _ = Task.Run(async () =>
            {
                try
                {
                    var progress = new Progress<int>(p =>
                    {
                        if (_jobs.TryGetValue(jobId, out var current))
                            current.ProgressPercent = p;
                    });

                    var report = await BuildReportAsync(type, period, anchorDate, progress);
                    status.Report = report;
                    status.ProgressPercent = 100;
                    status.Status = "Completed";
                    status.Message = "Rapport gereed.";
                }
                catch (Exception ex)
                {
                    status.Status = "Failed";
                    status.Message = $"Verwerking mislukt: {ex.Message}";
                }
            });

            return jobId;
        }

        public ReportJobStatusViewModel? GetJobStatus(string jobId) =>
            _jobs.TryGetValue(jobId, out var status) ? status : null;

        public byte[] BuildPdf(OwnerReportViewModel report) => PdfReportHelper.GenerateReportPdf(report);
        public byte[] BuildCsv(OwnerReportViewModel report) => PdfReportHelper.GenerateCsvFallback(report);
    }
}

