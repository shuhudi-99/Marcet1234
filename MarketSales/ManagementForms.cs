using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;

namespace MarketSales
{
    internal sealed class FormZoomController
    {
        private sealed class Metrics
        {
            public Rectangle Bounds;
            public float FontSize;
            public bool HasBounds;
        }

        private readonly Dictionary<Control, Metrics> original = new Dictionary<Control, Metrics>();
        private readonly Form form;
        private float scale = 1.0F;

        public FormZoomController(Form owner)
        {
            form = owner;
            Capture(owner);
        }

        private void Capture(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                original[c] = new Metrics
                {
                    Bounds = c.Bounds,
                    FontSize = c.Font == null ? 10F : c.Font.Size,
                    HasBounds = c.Dock == DockStyle.None
                };
                Capture(c);
            }
        }

        public void Change(float amount)
        {
            scale = Math.Max(0.8F, Math.Min(1.3F, scale + amount));
            Apply(form);
        }

        private void Apply(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                Metrics m;
                if (original.TryGetValue(c, out m))
                {
                    float fontSize = Math.Max(7F, Math.Min(22F, m.FontSize * scale));
                    c.Font = new Font(c.Font.FontFamily, fontSize, c.Font.Style);
                    if (m.HasBounds)
                    {
                        c.Bounds = new Rectangle(
                            (int)Math.Round(m.Bounds.X * scale),
                            (int)Math.Round(m.Bounds.Y * scale),
                            Math.Max(25, (int)Math.Round(m.Bounds.Width * scale)),
                            Math.Max(20, (int)Math.Round(m.Bounds.Height * scale)));
                    }
                    DataGridView grid = c as DataGridView;
                    if (grid != null)
                    {
                        grid.DefaultCellStyle.Font = new Font("Segoe UI", Math.Max(7F, 9.5F * scale));
                        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", Math.Max(7F, 9.5F * scale), FontStyle.Bold);
                        grid.RowTemplate.Height = Math.Max(22, (int)Math.Round(34 * scale));
                        grid.ColumnHeadersHeight = Math.Max(28, (int)Math.Round(38 * scale));
                    }
                }
                Apply(c);
            }
        }
    }

    internal static class UiStyle
    {
        public static readonly Color Green = Color.FromArgb(22, 128, 82);
        public static readonly Color DarkGreen = Color.FromArgb(17, 79, 57);
        public static readonly Color Pale = Color.FromArgb(241, 249, 244);
        public static Button Button(string text, int width = 140)
        {
            var b = new Button { Text = text, Width = width, Height = 38, BackColor = Green, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F) };
            b.FlatAppearance.BorderSize = 0; return b;
        }
        public static DataGridView Grid()
        {
            return new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, EnableHeadersVisualStyles = false, ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = DarkGreen, ForeColor = Color.White, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) },
                DefaultCellStyle = new DataGridViewCellStyle { Font = new Font("Segoe UI", 9.5F), SelectionBackColor = Color.FromArgb(204, 235, 217), SelectionForeColor = Color.Black } };
        }
        public static TextBox Box(int width = 180) { return new TextBox { Width = width, Font = new Font("Segoe UI", 10F) }; }
        public static Label Caption(string value) { return new Label { Text = value, AutoSize = true, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(5, 7, 5, 0) }; }
        public static void PrepareWorkForm(Form form)
        {
            form.WindowState = FormWindowState.Normal;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.Size = new Size(
                Math.Min(1120, Screen.PrimaryScreen.WorkingArea.Width - 50),
                Math.Min(700, Screen.PrimaryScreen.WorkingArea.Height - 50));
            form.MinimumSize = new Size(820, 540);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.AutoScroll = true;
            form.BackColor = Pale;
            form.Font = new Font("Segoe UI", 9.5F);
            form.RightToLeft = RightToLeft.Yes;
            form.RightToLeftLayout = true;

            ApplyTheme(form);
        }
        private static void ApplyTheme(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                var grid = control as DataGridView;
                if (grid != null)
                {
                    grid.BackgroundColor = Color.White;
                    grid.BorderStyle = BorderStyle.None;
                    grid.EnableHeadersVisualStyles = false;
                    grid.ColumnHeadersDefaultCellStyle.BackColor = DarkGreen;
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                    grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                    grid.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
                    grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(207, 238, 220);
                    grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 60, 42);
                    grid.RowTemplate.Height = 34;
                }
                var button = control as Button;
                if (button != null)
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 0;
                    if (button.BackColor == SystemColors.Control || button.BackColor == Color.Empty) button.BackColor = Green;
                    if (button.BackColor == Green || button.BackColor == DarkGreen) button.ForeColor = Color.White;
                    button.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                    button.Cursor = Cursors.Hand;
                }
                ApplyTheme(control);
            }
        }
        public static Image CreateBrandImage()
        {
            var bitmap = new Bitmap(76, 76);
            using (var g = Graphics.FromImage(bitmap))
            using (var fill = new SolidBrush(Color.White))
            using (var green = new SolidBrush(Color.FromArgb(40, 170, 112)))
            using (var dark = new Pen(Color.FromArgb(17, 79, 57), 5))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.FillEllipse(fill, 3, 3, 70, 70);
                g.FillRectangle(green, 17, 25, 42, 25);
                g.DrawLine(dark, 12, 18, 20, 18); g.DrawLine(dark, 20, 18, 25, 49);
                g.DrawLine(dark, 25, 49, 56, 49); g.DrawEllipse(dark, 25, 53, 7, 7); g.DrawEllipse(dark, 48, 53, 7, 7);
                g.DrawLine(dark, 27, 32, 56, 32);
            }
            return bitmap;
        }
    }

    public class ExpensesForm : Form
    {
        private readonly TextBox titleBox = UiStyle.Box(240), amountBox = UiStyle.Box(130), notesBox = UiStyle.Box(280); private readonly DataGridView grid = UiStyle.Grid();
        public ExpensesForm() { Text="إدارة المصروفات"; RightToLeft=RightToLeft.Yes; RightToLeftLayout=true; Size=new Size(950,600); StartPosition=FormStartPosition.CenterParent; BackColor=UiStyle.Pale; Font=new Font("Segoe UI",10F);
            var bar=new FlowLayoutPanel { Dock=DockStyle.Top,Height=100,Padding=new Padding(12),FlowDirection=FlowDirection.RightToLeft,WrapContents=true };
            bar.Controls.Add(UiStyle.Caption("بيان المصروف"));bar.Controls.Add(titleBox);bar.Controls.Add(UiStyle.Caption("المبلغ د.ل"));bar.Controls.Add(amountBox);bar.Controls.Add(UiStyle.Caption("ملاحظات"));bar.Controls.Add(notesBox);
            var add=UiStyle.Button("تسجيل المصروف");add.Click+=(s,e)=>AddExpense();bar.Controls.Add(add); Controls.Add(grid);Controls.Add(bar);LoadRows(); }
        private void AddExpense(){decimal amount;if(string.IsNullOrWhiteSpace(titleBox.Text)||!decimal.TryParse(amountBox.Text,out amount)||amount<=0){MessageBox.Show("أدخل بيان المصروف ومبلغاً صحيحاً أكبر من صفر.");return;}
            Database.Execute("INSERT INTO Expenses(Title,Amount,Notes,CreatedAt) VALUES(@t,@a,@n,@d)",new SQLiteParameter("@t",titleBox.Text.Trim()),new SQLiteParameter("@a",amount),new SQLiteParameter("@n",notesBox.Text.Trim()),new SQLiteParameter("@d",DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            titleBox.Clear();amountBox.Clear();notesBox.Clear();LoadRows(); }
        private void LoadRows(){grid.DataSource=Database.Query("SELECT Id AS 'الرقم',Title AS 'البيان',Amount AS 'المبلغ (د.ل)',Notes AS 'ملاحظات',CreatedAt AS 'التاريخ' FROM Expenses ORDER BY Id DESC");}
    }

    public class ReportsForm : Form
    {
        private readonly DateTimePicker from=new DateTimePicker { Format=DateTimePickerFormat.Short,Width=130 }, to=new DateTimePicker { Format=DateTimePickerFormat.Short,Width=130 };
        private readonly DataGridView grid=UiStyle.Grid(); private readonly Label summary=new Label { Dock=DockStyle.Bottom,Height=55,TextAlign=ContentAlignment.MiddleRight,Font=new Font("Segoe UI",12,FontStyle.Bold),ForeColor=UiStyle.DarkGreen,Padding=new Padding(10) };
        public ReportsForm(){Text="تقارير المبيعات";RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;Size=new Size(1000,650);StartPosition=FormStartPosition.CenterParent;BackColor=UiStyle.Pale;Font=new Font("Segoe UI",10F);
            var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=65,Padding=new Padding(10),FlowDirection=FlowDirection.RightToLeft};bar.Controls.Add(UiStyle.Caption("من"));bar.Controls.Add(from);bar.Controls.Add(UiStyle.Caption("إلى"));bar.Controls.Add(to);
            var show=UiStyle.Button("عرض التقرير");show.Click+=(s,e)=>LoadReport();bar.Controls.Add(show);var export=UiStyle.Button("تصدير CSV",110);export.Click+=(s,e)=>Export();bar.Controls.Add(export);
            Controls.Add(grid);Controls.Add(summary);Controls.Add(bar);from.Value=DateTime.Today.AddDays(-30);to.Value=DateTime.Today;LoadReport();}
        private DataTable Current(){return Database.Query("SELECT InvoiceNo AS 'رقم الفاتورة',Subtotal AS 'قبل الخصم',Discount AS 'الخصم',Total AS 'الإجمالي د.ل',Paid AS 'المدفوع د.ل',Remaining AS 'المتبقي د.ل',PaymentMethod AS 'طريقة الدفع',PaymentReference AS 'رقم المرجع',CreatedAt AS 'التاريخ' FROM Sales WHERE date(CreatedAt)>=date(@f) AND date(CreatedAt)<=date(@t) ORDER BY Id DESC",new SQLiteParameter("@f",from.Value.ToString("yyyy-MM-dd")),new SQLiteParameter("@t",to.Value.ToString("yyyy-MM-dd")));}
        private void LoadReport(){var dt=Current();grid.DataSource=dt;decimal total=0,paid=0,remaining=0;foreach(DataRow r in dt.Rows){total+=Convert.ToDecimal(r["الإجمالي د.ل"]);paid+=Convert.ToDecimal(r["المدفوع د.ل"]);remaining+=Convert.ToDecimal(r["المتبقي د.ل"]);}summary.Text="عدد الفواتير: "+dt.Rows.Count+"     إجمالي المبيعات: "+total.ToString("N2")+" د.ل     المدفوع: "+paid.ToString("N2")+" د.ل     المتبقي: "+remaining.ToString("N2")+" د.ل";}
        private void Export(){var dt=Current();using(var dialog=new SaveFileDialog{Filter="CSV UTF-8 (*.csv)|*.csv",FileName="SalesReport.csv"}){if(dialog.ShowDialog()!=DialogResult.OK)return;using(var writer=new StreamWriter(dialog.FileName,false,System.Text.Encoding.UTF8)){for(int c=0;c<dt.Columns.Count;c++){if(c>0)writer.Write(",");writer.Write("\""+dt.Columns[c].ColumnName.Replace("\"","\"\"")+"\"");}writer.WriteLine();foreach(DataRow row in dt.Rows){for(int c=0;c<dt.Columns.Count;c++){if(c>0)writer.Write(",");writer.Write("\""+Convert.ToString(row[c]).Replace("\"","\"\"")+"\"");}writer.WriteLine();}}MessageBox.Show("تم تصدير التقرير.");}}
    }
}
