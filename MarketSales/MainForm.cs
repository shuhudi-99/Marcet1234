using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MarketSales
{
    public class MainForm : Form
    {
        private readonly Panel content = new Panel();
        private readonly Label title = new Label();
        private readonly AppUser currentUser;

        public MainForm(AppUser user)
        {
            currentUser = user;
            Text = "منظومة مبيعات السوق";
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Normal;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(900, 580);
            Size = new Size(
                Math.Min(1180, Screen.PrimaryScreen.WorkingArea.Width - 40),
                Math.Min(740, Screen.PrimaryScreen.WorkingArea.Height - 40));
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = UiStyle.Pale;
            Font = new Font("Segoe UI", 10F);
            BuildLayout();
            ShowDashboard();
        }

        private void BuildLayout()
        {
            var sidebar = new Panel { Dock = DockStyle.Right, Width = 205, BackColor = UiStyle.DarkGreen, AutoScroll = true };
            var brand = new Panel { Dock = DockStyle.Top, Height = 105, BackColor = UiStyle.DarkGreen };
            var logo = new PictureBox { Image = UiStyle.CreateBrandImage(), SizeMode = PictureBoxSizeMode.Zoom, Width = 56, Height = 56, Top = 5, Left = 72 };
            var brandText = new Label { Text = StoreSettingsService.Get("StoreName", "منظومة المبيعات") + "\nإدارة ذكية لمتجرك", Dock = DockStyle.Bottom, Height = 42,
                ForeColor = Color.White, Font = new Font("Segoe UI", 11, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            brand.Controls.Add(logo); brand.Controls.Add(brandText); sidebar.Controls.Add(brand);

            AddNav(sidebar, "▦   لوحة التحكم", ShowDashboard, "المدير", "المحاسب", "الكاشير");
            AddNav(sidebar, "▣   نقطة البيع", () => OpenChild(new SalesForm()), "المدير", "الكاشير");
            AddNav(sidebar, "▤   المنتجات والمخزون", () => OpenChild(new ProductsForm()), "المدير", "الكاشير", "المحاسب");
            AddNav(sidebar, "▥   طباعة ملصقات الباركود", () => OpenChild(new BarcodeLabelsForm()), "المدير", "الكاشير", "المحاسب");
            AddNav(sidebar, "▧   المصروفات", () => OpenChild(new ExpensesForm()), "المدير", "المحاسب");
            AddNav(sidebar, "▣   الموردون", () => OpenChild(new SuppliersForm()), "المدير", "المحاسب");
            AddNav(sidebar, "▤   المشتريات", () => OpenChild(new PurchasesForm()), "المدير", "المحاسب");
            AddNav(sidebar, "↩   مرتجعات المبيعات", () => OpenChild(new ReturnsForm()), "المدير", "المحاسب");
            AddNav(sidebar, "▥   التقارير", () => OpenChild(new ReportsForm()), "المدير", "المحاسب");
            AddNav(sidebar, "▣   نسخ احتياطي", BackupDatabase, "المدير");
            AddNav(sidebar, "♙   المستخدمون والصلاحيات", () => OpenChild(new UsersForm()), "المدير");
            AddNav(sidebar, "◷   سجل حركة الموظفين", () => OpenChild(new AuditForm()), "المدير");
            AddNav(sidebar, "🏪   إعدادات المتجر والشعار", () => OpenChild(new StoreSettingsForm()), "المدير");
            AddNav(sidebar, "⇥   تسجيل الخروج", () => { if (MessageBox.Show("هل تريد تسجيل الخروج؟", "تأكيد", MessageBoxButtons.YesNo) == DialogResult.Yes) { AuditService.Log("تسجيل خروج", "تم تسجيل خروج المستخدم"); Application.Restart(); } }, "المدير", "المحاسب", "الكاشير");
            AddNav(sidebar, "⚙   العملة: دينار ليبي", () => MessageBox.Show("العملة المعتمدة في هذه النسخة: الدينار الليبي (د.ل).", "إعدادات العملة"), "المدير", "المحاسب", "الكاشير");
            Controls.Add(sidebar);

            var top = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.White };
            title.Text = StoreSettingsService.Get("StoreName", "منظومة المبيعات") + " - " + currentUser.UserName + " (" + currentUser.Role + ")";
            title.Dock = DockStyle.Right;
            title.Width = 300;
            title.TextAlign = ContentAlignment.MiddleRight;
            title.Font = new Font("Segoe UI", 17, FontStyle.Bold);
            title.ForeColor = UiStyle.DarkGreen;
            top.Controls.Add(title);
            Controls.Add(top);

            content.Dock = DockStyle.Fill;
            content.Padding = new Padding(14);
            Controls.Add(content);
            content.BringToFront();
        }

        private void AddNav(Panel sidebar, string caption, Action action, params string[] allowedRoles)
        {
            bool allowed = false;
            foreach (string role in allowedRoles) if (currentUser != null && currentUser.Role == role) allowed = true;
            if (!allowed) return;
            var button = new Button { Text = caption, Dock = DockStyle.Top, Height = 46,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = UiStyle.DarkGreen,
                TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(12, 0, 18, 0),
                Font = new Font("Segoe UI", 10.5F) };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(32, 111, 76);
            button.Click += (s, e) => action();
            sidebar.Controls.Add(button);
            button.BringToFront();
        }

        private void ShowDashboard()
        {
            title.Text = StoreSettingsService.Get("StoreName", "منظومة المبيعات") + " - لوحة التحكم - " + currentUser.UserName + " (" + currentUser.Role + ")";
            content.Controls.Clear();
            var flow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 155, WrapContents = true, FlowDirection = FlowDirection.RightToLeft };
            AddStat(flow, "إجمالي المنتجات", Convert.ToString(Database.Scalar("SELECT COUNT(*) FROM Products")), "▤");
            AddStat(flow, "فواتير اليوم", Convert.ToString(Database.Scalar("SELECT COUNT(*) FROM Sales WHERE date(CreatedAt)=date('now','localtime')")), "▣");
            AddStat(flow, "مبيعات اليوم", Convert.ToDecimal(Database.Scalar("SELECT IFNULL(SUM(Total),0) FROM Sales WHERE date(CreatedAt)=date('now','localtime')")).ToString("N2") + " د.ل", "د.ل");
            AddStat(flow, "أصناف منخفضة", Convert.ToString(Database.Scalar("SELECT COUNT(*) FROM Products WHERE Quantity<=MinimumQuantity AND IsActive=1")), "!");
            content.Controls.Add(flow);

            var heading = new Label { Text = "مرحباً بك في منظومة مبيعات السوق", Dock = DockStyle.Top, Height = 65,
                Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = UiStyle.DarkGreen, TextAlign = ContentAlignment.MiddleRight };
            content.Controls.Add(heading);
            heading.BringToFront();
            var recent = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None, RowHeadersVisible = false, AllowUserToAddRows = false };
            recent.DataSource = Database.Query("SELECT InvoiceNo AS 'رقم الفاتورة', Total AS 'الإجمالي', Paid AS 'المدفوع', CreatedAt AS 'التاريخ' FROM Sales ORDER BY Id DESC LIMIT 10");
            content.Controls.Add(recent);
        }

        private void AddStat(FlowLayoutPanel parent, string caption, string value, string icon)
        {
            var card = new Panel { Width = 225, Height = 118, BackColor = Color.White, Margin = new Padding(8), Padding = new Padding(12) };
            var ico = new Label { Text = icon, Dock = DockStyle.Right, Width = 48, ForeColor = UiStyle.Green,
                Font = new Font("Segoe UI", 23, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            var val = new Label { Text = value, Dock = DockStyle.Top, Height = 48, Font = new Font("Segoe UI", 19, FontStyle.Bold),
                ForeColor = UiStyle.DarkGreen, TextAlign = ContentAlignment.MiddleRight };
            var cap = new Label { Text = caption, Dock = DockStyle.Bottom, Height = 30, ForeColor = Color.Gray, TextAlign = ContentAlignment.MiddleRight };
            card.Controls.Add(ico); card.Controls.Add(cap); card.Controls.Add(val); parent.Controls.Add(card);
        }

        private void BackupDatabase()
        {
            using (var dialog = new SaveFileDialog { Filter = "SQLite Database (*.db)|*.db", FileName = "MarketSales_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".db" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { File.Copy(Database.DatabaseFilePath, dialog.FileName, true); MessageBox.Show("تم حفظ النسخة الاحتياطية بنجاح.", "نسخ احتياطي", MessageBoxButtons.OK, MessageBoxIcon.Information); }
                catch (Exception ex) { MessageBox.Show("تعذر إنشاء النسخة الاحتياطية: " + ex.Message); }
            }
        }

        private void OpenChild(Form form)
        {
            title.Text = form.Text;
            UiStyle.PrepareWorkForm(form);
            form.StartPosition = FormStartPosition.CenterParent;
            form.ShowDialog(this);
            ShowDashboard();
        }
    }
}
