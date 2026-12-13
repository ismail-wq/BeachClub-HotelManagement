using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Hotel.Domain.Entities;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Infrastructure.Services;

public class ReservationDocumentService : IReservationDocumentService
{
    public byte[] CreateQrPng(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(10);
    }

    public byte[] CreatePdf(Reservation r)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var qr = CreateQrPng($"RES:{r.ConfirmationCode}");

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Size(PageSizes.A4);

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("BEACH CLUB").FontSize(18).Bold().FontColor(Colors.Blue.Darken2);
                        col.Item().Text("Bon de réservation").FontSize(12).FontColor(Colors.Grey.Darken1);
                    });
                    row.ConstantItem(80).Image(qr);
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Background(Colors.Grey.Lighten3).Padding(12).Column(c =>
                    {
                        c.Item().Text($"Référence : {r.ConfirmationCode}").FontSize(14).Bold();
                        c.Item().Text($"Statut : {r.Status}");
                    });
                    col.Item().Text($"Client : {r.Customer?.FullName ?? "—"}");
                    col.Item().Text($"Chambre : {r.Room?.Number ?? "—"} ({r.Room?.RoomType?.Name ?? "—"})");
                    col.Item().Text($"Arrivée : {r.CheckIn:dd/MM/yyyy}");
                    col.Item().Text($"Départ : {r.CheckOut:dd/MM/yyyy}");
                    col.Item().Text($"Voyageurs : {r.Guests}");
                    col.Item().Text($"Montant total : {r.TotalAmount:0.00} €").Bold().FontSize(14);
                    if (!string.IsNullOrWhiteSpace(r.Notes))
                        col.Item().Text($"Notes : {r.Notes}");
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Merci pour votre confiance — ").FontSize(9);
                    t.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).FontSize(9);
                });
            });
        }).GeneratePdf();
    }

    public byte[] CreateExcel(IEnumerable<Reservation> reservations)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Réservations");
        string[] headers = ["Référence", "Client", "Chambre", "Arrivée", "Départ", "Voyageurs", "Montant", "Statut", "Créée le"];
        for (int i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];

        var header = ws.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#123B5D");
        header.Style.Font.FontColor = XLColor.White;

        int row = 2;
        foreach (var r in reservations)
        {
            ws.Cell(row, 1).Value = r.ConfirmationCode;
            ws.Cell(row, 2).Value = r.Customer?.FullName ?? "";
            ws.Cell(row, 3).Value = r.Room?.Number ?? "";
            ws.Cell(row, 4).Value = r.CheckIn;
            ws.Cell(row, 4).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(row, 5).Value = r.CheckOut;
            ws.Cell(row, 5).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(row, 6).Value = r.Guests;
            ws.Cell(row, 7).Value = r.TotalAmount;
            ws.Cell(row, 7).Style.NumberFormat.Format = "0.00";
            ws.Cell(row, 8).Value = ReservationStatusLabel(r.Status);
            ws.Cell(row, 9).Value = r.CreatedAt;
            ws.Cell(row, 9).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            row++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] CreateCsv(IEnumerable<Reservation> reservations)
    {
        using var ms = new MemoryStream();
        using var writer = new StreamWriter(ms, Encoding.UTF8);
        using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture) { Delimiter = ";" });

        csv.WriteField("Référence");
        csv.WriteField("Client");
        csv.WriteField("Chambre");
        csv.WriteField("Arrivée");
        csv.WriteField("Départ");
        csv.WriteField("Voyageurs");
        csv.WriteField("Montant (€)");
        csv.WriteField("Statut");
        csv.WriteField("Créée le");
        csv.NextRecord();

        foreach (var r in reservations)
        {
            csv.WriteField(r.ConfirmationCode);
            csv.WriteField(r.Customer?.FullName ?? "");
            csv.WriteField(r.Room?.Number ?? "");
            csv.WriteField(r.CheckIn.ToString("yyyy-MM-dd"));
            csv.WriteField(r.CheckOut.ToString("yyyy-MM-dd"));
            csv.WriteField(r.Guests);
            csv.WriteField(r.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture));
            csv.WriteField(ReservationStatusLabel(r.Status));
            csv.WriteField(r.CreatedAt.ToString("yyyy-MM-dd HH:mm"));
            csv.NextRecord();
        }

        writer.Flush();
        return ms.ToArray();
    }
    private static string ReservationStatusLabel(Hotel.Domain.Enums.ReservationStatus status) => status switch
    {
        Hotel.Domain.Enums.ReservationStatus.Pending => "En attente",
        Hotel.Domain.Enums.ReservationStatus.Confirmed => "Confirmée",
        Hotel.Domain.Enums.ReservationStatus.CheckedIn => "Arrivée effectuée",
        Hotel.Domain.Enums.ReservationStatus.CheckedOut => "Séjour terminé",
        Hotel.Domain.Enums.ReservationStatus.Cancelled => "Annulée",
        _ => status.ToString()
    };

}
