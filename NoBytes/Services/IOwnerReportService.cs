using System.Collections.Concurrent;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Services
{
    public interface IOwnerReportService
    {
        Task<OwnerReportViewModel> BuildReportAsync(ReportType type, ReportPeriod period, DateTime anchorDate, IProgress<int>? progress = null, CancellationToken ct = default);
        string EnqueueLargeReportJob(ReportType type, ReportPeriod period, DateTime anchorDate);
        ReportJobStatusViewModel? GetJobStatus(string jobId);
        byte[] BuildPdf(OwnerReportViewModel report);
        byte[] BuildCsv(OwnerReportViewModel report);
    }
}
