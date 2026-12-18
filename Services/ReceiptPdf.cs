using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public record ReceiptData(
        string BusinessName,
        string ConfirmationCode,
        string ClientName,
        string ServiceName,
        string ProviderName,
        string LocationName,
        DateTime StartLocal,
        int DurationMinutes,
        long PriceCents,
        int CancellationWindowHours);

    // Builds the PDF receipt that is attached to booking confirmation emails.
    public static class ReceiptPdf
    {
        static ReceiptPdf()
        {
            // The community license is free for organizations under $1M in annual revenue, which covers a class project.
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static byte[] Build(ReceiptData d)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.Letter);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(col =>
                    {
                        col.Item().Text(d.BusinessName).FontSize(18).Bold();
                        col.Item().Text("Appointment receipt").FontSize(13);
                    });

                    page.Content().PaddingTop(20).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(1);
                            c.RelativeColumn(2);
                        });

                        Row(table, "Confirmation #", d.ConfirmationCode);
                        Row(table, "Client", d.ClientName);
                        Row(table, "Service", d.ServiceName);
                        Row(table, "Provider", d.ProviderName);
                        Row(table, "Location", d.LocationName);
                        Row(table, "Date and time", d.StartLocal.ToString("dddd, MMMM d, yyyy h:mm tt"));
                        Row(table, "Length", $"{d.DurationMinutes} minutes");
                        Row(table, "Total", (d.PriceCents / 100m).ToString("C2"));
                    });

                    page.Footer().PaddingTop(20).Text(
                        $"Need to cancel? Cancel at least {d.CancellationWindowHours} hours before your appointment to avoid a fee.")
                        .FontSize(9);
                });
            }).GeneratePdf();
        }

        private static void Row(TableDescriptor table, string label, string value)
        {
            table.Cell().PaddingBottom(6).Text(label).SemiBold();
            table.Cell().PaddingBottom(6).Text(value);
        }
    }
}