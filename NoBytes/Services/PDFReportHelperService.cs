using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Restaurant.ViewModels;

namespace Restaurant.Services
{
    public static class PdfReportHelper
    {
        public static byte[] GenerateReportPdf(OwnerReportViewModel report)
        {
            if (report == null)
                throw new ArgumentNullException(nameof(report));

            if (!report.HasData)
                throw new InvalidOperationException("Kan geen PDF genereren zonder rapportdata.");

            var title = report.Type switch
            {
                ReportType.Reservations => "Reservatierapport",
                ReportType.Revenue => "Omzetrapport",
                ReportType.Feedback => "Feedbackrapport",
                _ => "Rapport"
            };

            var periodLabel = report.Period switch
            {
                ReportPeriod.Day => "Dag",
                ReportPeriod.Week => "Week",
                ReportPeriod.Month => "Maand",
                _ => report.Period.ToString()
            };

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Text(title).FontSize(18).Bold();
                        col.Item().Text($"Periode: {periodLabel} ({report.StartDate:dd-MM-yyyy} t/m {report.EndDate:dd-MM-yyyy})")
                            .FontColor(Colors.Grey.Darken1);
                        col.Item().Text($"Gegenereerd op: {report.GeneratedAt:dd-MM-yyyy HH:mm} | Records: {report.TotalRecords}")
                            .FontSize(9).FontColor(Colors.Grey.Medium);
                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                    });

                    page.Content().PaddingVertical(12).Column(col =>
                    {
                        if (report.Kpis.Count > 0)
                        {
                            col.Item().Row(row =>
                            {
                                foreach (var kpi in report.Kpis)
                                {
                                    row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
                                    {
                                        c.Item().Text(kpi.Key).FontSize(8).FontColor(Colors.Grey.Darken1);
                                        c.Item().Text(kpi.Value).FontSize(13).Bold();
                                    });
                                }
                            });
                            col.Item().PaddingTop(14);
                        }

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.ConstantColumn(65);
                                columns.ConstantColumn(90);
                                columns.RelativeColumn(3);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Periode").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Categorie").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Aantal").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Waarde").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Opmerking").Bold();
                            });

                            foreach (var r in report.Rows)
                            {
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(r.PeriodLabel);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(r.Category);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(r.Count.ToString());
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(r.Amount.ToString("0.00"));
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(r.Notes);
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Pagina ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
                });
            }).GeneratePdf();
        }

        public static byte[] GenerateCsvFallback(OwnerReportViewModel report)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Periode;Categorie;Aantal;Waarde;Opmerking");

            foreach (var r in report.Rows)
            {
                sb.AppendLine(string.Join(";",
                    Escape(r.PeriodLabel),
                    Escape(r.Category),
                    r.Count,
                    r.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    Escape(r.Notes)));
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        private static string Escape(string? value)
        {
            value ??= string.Empty;
            if (value.Contains(';') || value.Contains('"') || value.Contains('\n'))
                return $"\"{value.Replace("\"", "\"\"")}\"";
            return value;
        }
    }
}
