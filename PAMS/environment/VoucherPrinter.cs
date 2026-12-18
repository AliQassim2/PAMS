using System.Drawing.Printing;
using System.Globalization;

namespace PAMS.environment
{
    /// <summary>What goes on a printed voucher.</summary>
    public record VoucherPrintData(
        bool IsPayment,
        string Number,
        DateTime Date,
        decimal Amount,
        string ProjectName,
        string? ExecutorName,
        string? Notes);

    /// <summary>
    /// Prints a payment (سند صرف) or receipt (سند قبض) voucher on A5 landscape, right to left,
    /// with the amount in figures and in words, and signature boxes. Opens a print preview.
    /// </summary>
    public static class VoucherPrinter
    {
        public static string OrganisationName { get; set; } = "نظام ادارة المشاريع والمدفوعات";

        public static void ShowPreview(VoucherPrintData data, IWin32Window? owner = null)
        {
            using var document = new PrintDocument { DocumentName = Title(data) + " " + data.Number };
            document.DefaultPageSettings.PaperSize =
                new PaperSize("A5", 583, 827); // hundredths of an inch
            document.DefaultPageSettings.Landscape = true;
            document.DefaultPageSettings.Margins = new Margins(40, 40, 40, 40);
            document.PrintPage += (_, e) => Draw(e.Graphics!, e.MarginBounds, data);

            using var preview = new PrintPreviewDialog
            {
                Document = document,
                Width = 1000,
                Height = 760,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                StartPosition = FormStartPosition.CenterParent
            };
            preview.ShowDialog(owner);
        }

        public static string Title(VoucherPrintData data) => data.IsPayment ? "سند صرف" : "سند قبض";

        private static void Draw(Graphics g, Rectangle area, VoucherPrintData data)
        {
            using var titleFont = new Font("Arial", 20, FontStyle.Bold);
            using var headerFont = new Font("Arial", 12, FontStyle.Bold);
            using var bodyFont = new Font("Arial", 12);
            using var smallFont = new Font("Arial", 10);
            using var pen = new Pen(Color.Black, 1.5f);

            var rtl = new StringFormat(StringFormatFlags.DirectionRightToLeft) { Alignment = StringAlignment.Near };
            var center = new StringFormat(StringFormatFlags.DirectionRightToLeft)
            { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            g.DrawRectangle(pen, area);
            int x = area.Left + 20, width = area.Width - 40, y = area.Top + 15;

            // Header: organisation, title, number and date
            g.DrawString(OrganisationName, headerFont, Brushes.Black, new RectangleF(x, y, width, 25), center);
            y += 30;
            g.DrawString(Title(data), titleFont, Brushes.Black, new RectangleF(x, y, width, 40), center);
            y += 50;
            g.DrawString($"رقم السند: {data.Number}", bodyFont, Brushes.Black, new RectangleF(x, y, width, 25), rtl);
            var left = new StringFormat(rtl) { Alignment = StringAlignment.Far };
            g.DrawString($"التاريخ: {data.Date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture)}", bodyFont, Brushes.Black,
                new RectangleF(x, y, width, 25), left);
            y += 35;
            g.DrawLine(pen, x, y, x + width, y);
            y += 15;

            // Body rows
            void Row(string label, string value)
            {
                g.DrawString($"{label}: {value}", bodyFont, Brushes.Black, new RectangleF(x, y, width, 25), rtl);
                y += 32;
            }

            Row("المبلغ", data.Amount.ToString("N0", CultureInfo.InvariantCulture) + " دينار");
            Row("المبلغ كتابة", Tafqeet.ToDinarText(data.Amount));
            Row("المشروع", data.ProjectName);
            if (data.IsPayment)
                Row("الجهة المنفذة", data.ExecutorName ?? "");
            Row(data.IsPayment ? "وذلك عن" : "الملاحظات", string.IsNullOrWhiteSpace(data.Notes) ? "-" : data.Notes!);

            // Signature boxes along the bottom
            string[] signatures = data.IsPayment
                ? ["المحاسب", "المدير المالي", "المستلم"]
                : ["المحاسب", "المدير المالي", "المسلِّم"];
            int boxWidth = width / signatures.Length, boxTop = area.Bottom - 80;
            for (int i = 0; i < signatures.Length; i++)
            {
                // right to left: first signature on the right
                int bx = x + width - (i + 1) * boxWidth;
                g.DrawString(signatures[i], smallFont, Brushes.Black, new RectangleF(bx, boxTop, boxWidth, 20), center);
                g.DrawLine(Pens.Black, bx + 20, boxTop + 55, bx + boxWidth - 20, boxTop + 55);
            }
        }
    }
}
