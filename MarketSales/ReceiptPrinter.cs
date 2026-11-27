using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace MarketSales
{
    /// <summary>طباعة فاتورة حرارية بعرض 80 مم (تحتاج تعريف طابعة حرارية في Windows).</summary>
    public static class ReceiptPrinter
    {
        public static void PreviewAndPrint(string invoiceNo, IWin32Window owner)
        {
            DataTable header = Database.Query(@"SELECT InvoiceNo,Subtotal,Discount,Total,Paid,Remaining,PaymentMethod,PaymentReference,CreatedAt
FROM Sales WHERE InvoiceNo=@n", new SQLiteParameter("@n", invoiceNo));
            if (header.Rows.Count == 0)
            {
                MessageBox.Show(owner, "تعذر العثور على الفاتورة المطلوبة.", "طباعة الفاتورة", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DataRow h = header.Rows[0];
            DataTable items = Database.Query(@"SELECT ProductName,Quantity,UnitPrice,LineTotal
FROM SaleItems WHERE SaleId=(SELECT Id FROM Sales WHERE InvoiceNo=@n) ORDER BY Id", new SQLiteParameter("@n", invoiceNo));

            using (var document = new PrintDocument())
            {
                document.DocumentName = "فاتورة " + invoiceNo;
                document.DefaultPageSettings.Margins = new Margins(8, 8, 8, 8);
                // 80 مم = 315 جزءاً من مئة البوصة تقريباً. الارتفاع يحسب حسب عدد الأصناف.
                int paperHeight = Math.Max(650, 570 + items.Rows.Count * 42);
                var receiptSize = new PaperSize("إيصال حراري 80 مم", 315, paperHeight);
                document.DefaultPageSettings.PaperSize = receiptSize;
                document.PrinterSettings.DefaultPageSettings.PaperSize = receiptSize;
                document.OriginAtMargins = true;

                document.PrintPage += (sender, e) => DrawReceipt(e, h, items, invoiceNo);

                using (var printer = new PrintDialog())
                {
                    printer.AllowSomePages = false;
                    printer.AllowSelection = false;
                    printer.UseEXDialog = true;
                    printer.Document = document;
                    if (printer.ShowDialog(owner) != DialogResult.OK) return;
                    document.PrinterSettings = printer.PrinterSettings;
                    document.DefaultPageSettings.PaperSize = receiptSize;
                    document.DefaultPageSettings.Margins = new Margins(8, 8, 8, 8);

                    using (var preview = new PrintPreviewDialog())
                    {
                        preview.Document = document;
                        preview.Width = 430;
                        preview.Height = 720;
                        preview.StartPosition = FormStartPosition.CenterParent;
                        if (preview.ShowDialog(owner) != DialogResult.OK) return;
                    }
                    if (MessageBox.Show(owner, "هل تريد طباعة الفاتورة الآن على الطابعة المحددة؟", "تأكيد الطباعة", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        try { document.Print(); }
                        catch (Exception ex)
                        {
                            MessageBox.Show(owner, "تعذرت الطباعة. تأكد من تشغيل الطابعة وتعريفها في Windows.\n" + ex.Message,
                                "خطأ في الطباعة", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }

        private static void DrawReceipt(PrintPageEventArgs e, DataRow h, DataTable items, string invoiceNo)
        {
            Graphics g = e.Graphics;
            float width = e.MarginBounds.Width;
            float y = 0;
            float right = width;
            using (var normal = new Font("Arial", 8.5f, FontStyle.Regular))
            using (var bold = new Font("Arial", 9f, FontStyle.Bold))
            using (var storeFont = new Font("Arial", 12f, FontStyle.Bold))
            using (var small = new Font("Arial", 7f, FontStyle.Regular))
            using (var brush = new SolidBrush(Color.Black))
            using (var pen = new Pen(Color.Black, 0.7f))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft })
            {
                string storeName = StoreSettingsService.Get("StoreName", "متجري");
                string address = StoreSettingsService.Get("StoreAddress", "");
                string phone = StoreSettingsService.Get("StorePhone", "");
                string logoPath = StoreFiles.Resolve(StoreSettingsService.Get("StoreLogo", ""));
                if (!string.IsNullOrEmpty(logoPath))
                {
                    try
                    {
                        using (Image logo = Image.FromFile(logoPath))
                        {
                            float logoW = Math.Min(58, width * 0.42f);
                            float logoH = 58;
                            g.DrawImage(logo, (width - logoW) / 2f, y, logoW, logoH);
                            y += logoH + 4;
                        }
                    }
                    catch { }
                }
                g.DrawString(storeName, storeFont, brush, new RectangleF(0, y, width, 25), center); y += 26;
                if (!string.IsNullOrWhiteSpace(address)) { g.DrawString(address, small, brush, new RectangleF(0, y, width, 18), center); y += 18; }
                if (!string.IsNullOrWhiteSpace(phone)) { g.DrawString("هاتف: " + phone, small, brush, new RectangleF(0, y, width, 18), center); y += 18; }
                g.DrawLine(pen, 0, y, width, y); y += 5;
                g.DrawString("فاتورة مبيعات", bold, brush, new RectangleF(0, y, width, 20), center); y += 21;
                DrawRight(g, "رقم الفاتورة: " + invoiceNo, normal, brush, right, ref y, 18);
                DrawRight(g, "التاريخ: " + Convert.ToString(h["CreatedAt"]), normal, brush, right, ref y, 18);
                g.DrawLine(pen, 0, y, width, y); y += 5;

                // جدول مبسط يناسب عرض الورق الحراري.
                g.DrawString("الصنف", bold, brush, new RectangleF(0, y, width * .52f, 18), far);
                g.DrawString("كمية", bold, brush, new RectangleF(width * .52f, y, width * .16f, 18), center);
                g.DrawString("السعر", bold, brush, new RectangleF(width * .68f, y, width * .16f, 18), center);
                g.DrawString("الإجمالي", bold, brush, new RectangleF(width * .84f, y, width * .16f, 18), center);
                y += 20;
                foreach (DataRow row in items.Rows)
                {
                    string product = Convert.ToString(row["ProductName"]);
                    g.DrawString(product, normal, brush, new RectangleF(0, y, width * .52f, 34), far);
                    g.DrawString(Convert.ToDecimal(row["Quantity"]).ToString("0.##"), small, brush, new RectangleF(width * .52f, y, width * .16f, 34), center);
                    g.DrawString(Convert.ToDecimal(row["UnitPrice"]).ToString("0.00"), small, brush, new RectangleF(width * .68f, y, width * .16f, 34), center);
                    g.DrawString(Convert.ToDecimal(row["LineTotal"]).ToString("0.00"), small, brush, new RectangleF(width * .84f, y, width * .16f, 34), center);
                    y += 34;
                }
                g.DrawLine(pen, 0, y, width, y); y += 7;
                DrawRight(g, "قبل الخصم: " + Money(h["Subtotal"]), normal, brush, right, ref y, 18);
                DrawRight(g, "الخصم: " + Money(h["Discount"]), normal, brush, right, ref y, 18);
                DrawRight(g, "الإجمالي: " + Money(h["Total"]), bold, brush, right, ref y, 21);
                DrawRight(g, "المدفوع: " + Money(h["Paid"]), normal, brush, right, ref y, 18);
                DrawRight(g, "المتبقي: " + Money(h["Remaining"]), normal, brush, right, ref y, 18);
                DrawRight(g, "طريقة الدفع: " + Convert.ToString(h["PaymentMethod"]), normal, brush, right, ref y, 18);
                string reference = Convert.ToString(h["PaymentReference"]);
                if (!string.IsNullOrWhiteSpace(reference)) DrawRight(g, "المرجع: " + reference, small, brush, right, ref y, 17);
                g.DrawLine(pen, 0, y + 3, width, y + 3); y += 9;
                g.DrawString(StoreSettingsService.Get("InvoiceFooter", "شكراً لتعاملكم معنا"), bold, brush,
                    new RectangleF(0, y, width, 30), center);
            }
            e.HasMorePages = false;
        }

        private static void DrawRight(Graphics g, string text, Font font, Brush brush, float right, ref float y, float height)
        {
            using (var format = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft })
                g.DrawString(text, font, brush, new RectangleF(0, y, right, height), format);
            y += height;
        }

        private static string Money(object value)
        {
            return Convert.ToDecimal(value).ToString("N2") + " د.ل";
        }
    }
}
