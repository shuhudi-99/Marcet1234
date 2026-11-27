using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace MarketSales
{
    /// <summary>Prints 50 x 30 mm product labels. Barcode symbology is Code 39.</summary>
    public class BarcodeLabelsForm : Form
    {
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox searchBox = new TextBox();
        private readonly NumericUpDown copiesBox = new NumericUpDown();
        private readonly Label status = new Label();
        private readonly PrintDocument document = new PrintDocument();
        private readonly List<LabelItem> printQueue = new List<LabelItem>();
        private int queueIndex;
        private int copyIndex;

        private sealed class LabelItem
        {
            public string Name;
            public string Barcode;
            public decimal Price;
            public int Copies;
        }

        // Standard Code 39 encodings. Each character has nine elements: bar/space alternating.
        private static readonly Dictionary<char, string> Code39 = new Dictionary<char, string>
        {
            {'0',"nnnwwnwnn"},{'1',"wnnwnnnnw"},{'2',"nnwwnnnnw"},{'3',"wnwwnnnnn"},
            {'4',"nnnwwnnnw"},{'5',"wnnwwnnnn"},{'6',"nnwwwnnnn"},{'7',"nnnwnnwnw"},
            {'8',"wnnwnnwnn"},{'9',"nnwwnnwnn"},{'A',"wnnnnwnnw"},{'B',"nnwnnwnnw"},
            {'C',"wnwnnwnnn"},{'D',"nnnnwwnnw"},{'E',"wnnnwwnnn"},{'F',"nnwnwwnnn"},
            {'G',"nnnnnwwnw"},{'H',"wnnnnwwnn"},{'I',"nnwnnwwnn"},{'J',"nnnnwwwnn"},
            {'K',"wnnnnnnww"},{'L',"nnwnnnnww"},{'M',"wnwnnnnwn"},{'N',"nnnnwnnww"},
            {'O',"wnnnwnnwn"},{'P',"nnwnwnnwn"},{'Q',"nnnnnnwww"},{'R',"wnnnnnwwn"},
            {'S',"nnwnnnwwn"},{'T',"nnnnwnwwn"},{'U',"wwnnnnnnw"},{'V',"nwwnnnnnw"},
            {'W',"wwwnnnnnn"},{'X',"nwnnwnnnw"},{'Y',"wwnnwnnnn"},{'Z',"nwwnwnnnn"},
            {'-',"nwnnnnwnw"},{'.',"wwnnnnwnn"},{' ',"nwwnnnwnn"},{'$',"nwnwnwnnn"},
            {'/',"nwnwnnnwn"},{'+',"nwnnnwnwn"},{'%',"nnnwnwnwn"},{'*',"nwnnwnwnn"}
        };

        public BarcodeLabelsForm()
        {
            Text = "طباعة ملصقات الباركود";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.FromArgb(239, 248, 243);
            MinimumSize = new Size(850, 560);
            BuildUi();
            document.DocumentName = "ملصقات المنتجات - باركود";
            document.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
            document.DefaultPageSettings.Landscape = false;
            document.PrintPage += PrintLabelPage;
            LoadProducts();
        }

        private void BuildUi()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Color.White, Padding = new Padding(14) };
            var heading = new Label { Text = "طباعة ملصقات المنتجات", Dock = DockStyle.Top, Height = 34,
                Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.FromArgb(20, 105, 68), TextAlign = ContentAlignment.MiddleRight };
            header.Controls.Add(heading);
            var searchLabel = new Label { Text = "بحث بالاسم أو الباركود", Left = 590, Top = 52, Width = 190, Height = 25, TextAlign = ContentAlignment.MiddleRight };
            searchBox.Left = 390; searchBox.Top = 52; searchBox.Width = 195; searchBox.Height = 28;
            searchBox.TextChanged += (s, e) => LoadProducts();
            var copiesLabel = new Label { Text = "عدد النسخ لكل منتج", Left = 205, Top = 52, Width = 140, Height = 25, TextAlign = ContentAlignment.MiddleRight };
            copiesBox.Left = 125; copiesBox.Top = 52; copiesBox.Width = 70; copiesBox.Minimum = 1; copiesBox.Maximum = 999; copiesBox.Value = 1;
            header.Controls.Add(searchLabel); header.Controls.Add(searchBox); header.Controls.Add(copiesLabel); header.Controls.Add(copiesBox);
            Controls.Add(header);

            grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = true;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.None;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(20, 105, 68);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.EnableHeadersVisualStyles = false;
            Controls.Add(grid);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 76, BackColor = Color.White, Padding = new Padding(12) };
            var selectAll = MakeButton("تحديد الكل", 650, 17, Color.FromArgb(71, 85, 105));
            selectAll.Click += (s, e) => { grid.SelectAll(); UpdateStatus(); };
            var clear = MakeButton("إلغاء التحديد", 495, 17, Color.FromArgb(100, 116, 139));
            clear.Click += (s, e) => { grid.ClearSelection(); UpdateStatus(); };
            var preview = MakeButton("معاينة الملصقات", 330, 17, Color.FromArgb(20, 105, 68));
            preview.Click += (s, e) => PreviewLabels();
            var print = MakeButton("طباعة الملصقات", 165, 17, Color.FromArgb(22, 163, 74));
            print.Click += (s, e) => PrintLabels();
            status.Dock = DockStyle.Left; status.Width = 150; status.TextAlign = ContentAlignment.MiddleLeft;
            status.ForeColor = Color.FromArgb(20, 105, 68);
            footer.Controls.Add(selectAll); footer.Controls.Add(clear); footer.Controls.Add(preview); footer.Controls.Add(print); footer.Controls.Add(status);
            Controls.Add(footer);
            grid.SelectionChanged += (s, e) => UpdateStatus();
        }

        private Button MakeButton(string text, int x, int y, Color color)
        {
            return new Button { Text = text, Left = x, Top = y, Width = 150, Height = 42, BackColor = color,
                ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
        }

        private void LoadProducts()
        {
            string term = searchBox.Text.Trim();
            DataTable data = Database.Query(@"SELECT Id, Name AS 'اسم المنتج', IFNULL(Barcode,'') AS 'الباركود', SalePrice AS 'سعر البيع'
FROM Products WHERE IsActive=1 AND (@term='' OR Name LIKE @like OR Barcode LIKE @like) ORDER BY Name",
                new SQLiteParameter("@term", term), new SQLiteParameter("@like", "%" + term + "%"));
            grid.DataSource = data;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            int count = grid.SelectedRows.Count;
            status.Text = "المحدد: " + count + " منتج";
        }

        private bool PrepareQueue()
        {
            printQueue.Clear(); queueIndex = 0; copyIndex = 0;
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("حددي منتجاً واحداً على الأقل من القائمة.", "ملصقات الباركود", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            foreach (DataGridViewRow row in grid.SelectedRows)
            {
                string barcode = Convert.ToString(row.Cells["الباركود"].Value).Trim();
                string name = Convert.ToString(row.Cells["اسم المنتج"].Value).Trim();
                if (string.IsNullOrWhiteSpace(barcode))
                {
                    MessageBox.Show("المنتج (" + name + ") لا يحتوي على باركود. أضيفي الباركود من شاشة المنتجات أولاً.", "باركود غير مسجل", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                if (!CanEncode(barcode))
                {
                    MessageBox.Show("باركود المنتج (" + name + ") يحتوي على رموز غير مدعومة في Code 39. استخدمي الأرقام أو الحروف الإنجليزية الكبيرة والرموز - . $ / + % والمسافة.", "صيغة باركود غير مدعومة", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                printQueue.Add(new LabelItem { Name = name, Barcode = barcode.ToUpperInvariant(), Price = Convert.ToDecimal(row.Cells["سعر البيع"].Value), Copies = (int)copiesBox.Value });
            }
            printQueue.Reverse(); // grid selection order is bottom-up
            return true;
        }

        private bool CanEncode(string value)
        {
            foreach (char c in value.ToUpperInvariant()) if (!Code39.ContainsKey(c)) return false;
            return value.Length > 0;
        }

        private void ConfigureLabelPaper()
        {
            // 50 x 30 mm, expressed in hundredths of an inch.
            document.DefaultPageSettings.PaperSize = new PaperSize("Label 50x30mm", 197, 118);
            document.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
        }

        private void PreviewLabels()
        {
            if (!PrepareQueue()) return;
            ConfigureLabelPaper();
            using (var preview = new PrintPreviewDialog())
            {
                preview.Document = document;
                preview.Width = 1000; preview.Height = 750;
                preview.ShowDialog(this);
            }
        }

        private void PrintLabels()
        {
            if (!PrepareQueue()) return;
            ConfigureLabelPaper();
            using (var dialog = new PrintDialog { Document = document, UseEXDialog = true, AllowSomePages = false })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { document.Print(); }
                catch (Exception ex) { MessageBox.Show("تعذرت طباعة الملصقات: " + ex.Message, "خطأ طباعة", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void PrintLabelPage(object sender, PrintPageEventArgs e)
        {
            if (queueIndex >= printQueue.Count) { e.HasMorePages = false; return; }
            LabelItem item = printQueue[queueIndex];
            Graphics g = e.Graphics;
            g.PageUnit = GraphicsUnit.Millimeter;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            RectangleF bounds = new RectangleF(1.2F, 0.8F, 47.6F, 28.4F);
            using (var border = new Pen(Color.Gainsboro, 0.15F)) g.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width, bounds.Height);
            using (var nameFont = new Font("Arial", 7.2F, FontStyle.Bold, GraphicsUnit.Point))
            using (var priceFont = new Font("Arial", 8.5F, FontStyle.Bold, GraphicsUnit.Point))
            using (var textFont = new Font("Arial", 6.2F, FontStyle.Regular, GraphicsUnit.Point))
            using (var brush = new SolidBrush(Color.Black))
            {
                var nameRect = new RectangleF(2.2F, 1.2F, 45.6F, 5.0F);
                g.DrawString(item.Name, nameFont, brush, nameRect, CenterFormat());
                g.DrawString(item.Price.ToString("N2") + " د.ل", priceFont, brush, new RectangleF(2F, 6.1F, 46F, 4.3F), CenterFormat());
                DrawCode39(g, item.Barcode, new RectangleF(2.5F, 11.0F, 45F, 12.0F));
                g.DrawString(item.Barcode, textFont, brush, new RectangleF(2F, 23.2F, 46F, 3.2F), CenterFormat());
            }

            copyIndex++;
            if (copyIndex >= item.Copies) { copyIndex = 0; queueIndex++; }
            e.HasMorePages = queueIndex < printQueue.Count;
        }

        private StringFormat CenterFormat()
        {
            return new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        }

        private void DrawCode39(Graphics g, string value, RectangleF area)
        {
            string encoded = "*" + value.ToUpperInvariant() + "*";
            int totalModules = 0;
            foreach (char c in encoded) totalModules += Code39[c].Sum(ch => ch == 'w' ? 3 : 1) + 1;
            totalModules--; // no inter-character gap after the final stop character
            float narrow = area.Width / totalModules;
            float x = area.X;
            using (var black = new SolidBrush(Color.Black))
            {
                for (int ci = 0; ci < encoded.Length; ci++)
                {
                    string pattern = Code39[encoded[ci]];
                    for (int i = 0; i < pattern.Length; i++)
                    {
                        float width = narrow * (pattern[i] == 'w' ? 3F : 1F);
                        if (i % 2 == 0) g.FillRectangle(black, x, area.Y, width, area.Height);
                        x += width;
                    }
                    if (ci < encoded.Length - 1) x += narrow;
                }
            }
        }
    }
}
