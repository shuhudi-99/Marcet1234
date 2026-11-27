using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MarketSales
{
    public class AuditForm : Form
    {
        private readonly DataGridView grid = UiStyle.Grid();
        private readonly DateTimePicker from = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130 };
        private readonly DateTimePicker to = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130 };
        private readonly TextBox search = UiStyle.Box(210);
        private readonly Label summary = new Label { Dock = DockStyle.Bottom, Height = 42, TextAlign = ContentAlignment.MiddleRight, ForeColor = UiStyle.DarkGreen, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Padding = new Padding(12) };
        public AuditForm()
        {
            Text = "سجل حركة الموظفين"; RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            BackColor = UiStyle.Pale; Font = new Font("Segoe UI", 10F);
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(12), FlowDirection = FlowDirection.RightToLeft, WrapContents = true, BackColor = Color.White };
            bar.Controls.Add(UiStyle.Caption("من تاريخ")); bar.Controls.Add(from);
            bar.Controls.Add(UiStyle.Caption("إلى تاريخ")); bar.Controls.Add(to);
            bar.Controls.Add(UiStyle.Caption("بحث")); bar.Controls.Add(search);
            var refresh = UiStyle.Button("⟳ تحديث", 110); refresh.Click += (s, e) => LoadRows(); bar.Controls.Add(refresh);
            var export = UiStyle.Button("⇩ تصدير CSV", 130); export.Click += (s, e) => Export(); bar.Controls.Add(export);
            Controls.Add(grid); Controls.Add(summary); Controls.Add(bar);
            from.Value = DateTime.Today.AddDays(-30); to.Value = DateTime.Today;
            search.TextChanged += (s, e) => LoadRows(); LoadRows();
        }
        private DataTable Current()
        {
            return Database.Query(@"SELECT CreatedAt AS 'التاريخ والوقت',UserName AS 'المستخدم',Action AS 'نوع العملية',Details AS 'التفاصيل'
FROM AuditLog WHERE date(CreatedAt)>=date(@f) AND date(CreatedAt)<=date(@t)
AND (UserName LIKE @q OR Action LIKE @q OR IFNULL(Details,'') LIKE @q) ORDER BY Id DESC",
                new System.Data.SQLite.SQLiteParameter("@f", from.Value.ToString("yyyy-MM-dd")),
                new System.Data.SQLite.SQLiteParameter("@t", to.Value.ToString("yyyy-MM-dd")),
                new System.Data.SQLite.SQLiteParameter("@q", "%" + search.Text.Trim() + "%"));
        }
        private void LoadRows()
        {
            DataTable table = Current(); grid.DataSource = table;
            summary.Text = "عدد العمليات المسجلة: " + table.Rows.Count.ToString("N0") + "     |     السجل محفوظ محلياً داخل قاعدة بيانات المنظومة";
        }
        private void Export()
        {
            DataTable table = Current();
            using (var dialog = new SaveFileDialog { Filter = "CSV UTF-8 (*.csv)|*.csv", FileName = "AuditLog_" + DateTime.Now.ToString("yyyyMMdd") + ".csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                {
                    for (int c = 0; c < table.Columns.Count; c++) { if (c > 0) writer.Write(","); writer.Write("\"" + table.Columns[c].ColumnName.Replace("\"", "\"\"") + "\""); }
                    writer.WriteLine();
                    foreach (DataRow row in table.Rows)
                    {
                        for (int c = 0; c < table.Columns.Count; c++) { if (c > 0) writer.Write(","); writer.Write("\"" + Convert.ToString(row[c]).Replace("\"", "\"\"") + "\""); }
                        writer.WriteLine();
                    }
                }
                MessageBox.Show("تم تصدير سجل الحركات بنجاح.", "تصدير", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
