using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Data.SQLite;

namespace MarketSales
{
    public static class StoreFiles
    {
        public static string CopyImage(string source, string prefix)
        {
            if (string.IsNullOrWhiteSpace(source) || !File.Exists(source)) return null;
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Images");
            Directory.CreateDirectory(dir);
            string ext = Path.GetExtension(source).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp" && ext != ".gif")
                throw new InvalidOperationException("صيغة الصورة غير مدعومة. استخدم JPG أو PNG أو BMP أو GIF.");
            string name = prefix + "_" + Guid.NewGuid().ToString("N") + ext;
            string destination = Path.Combine(dir, name);
            File.Copy(source, destination, false);
            return Path.Combine("Data", "Images", name);
        }
        public static string Resolve(string relative)
        {
            if (string.IsNullOrWhiteSpace(relative)) return null;
            string full = Path.IsPathRooted(relative) ? relative : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relative);
            return File.Exists(full) ? full : null;
        }
    }

    public static class StoreSettingsService
    {
        public static string Get(string key, string fallback = "")
        {
            var t = Database.Query("SELECT SettingValue FROM StoreSettings WHERE SettingKey=@k", new SQLiteParameter("@k", key));
            return t.Rows.Count == 0 ? fallback : Convert.ToString(t.Rows[0][0]);
        }
        public static void Set(string key, string value)
        {
            Database.Execute("INSERT OR REPLACE INTO StoreSettings(SettingKey,SettingValue) VALUES(@k,@v)",
                new SQLiteParameter("@k", key), new SQLiteParameter("@v", value ?? ""));
        }
    }

    public class StoreSettingsForm : Form
    {
        private readonly TextBox name = new TextBox(), address = new TextBox(), phone = new TextBox(), logoPath = new TextBox(), footer = new TextBox();
        private readonly PictureBox preview = new PictureBox();
        public StoreSettingsForm()
        {
            Text = "إعدادات المتجر والهوية التجارية"; RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterParent; Size = new Size(820, 550); MinimumSize = new Size(760, 500); AutoScaleMode = AutoScaleMode.Dpi; AutoScroll = true; BackColor = UiStyle.Pale; Font = new Font("Segoe UI", 10F);
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(25), BackColor = Color.White };
            Controls.Add(panel);
            AddField(panel, "اسم المتجر", name, 25, 25, 430);
            AddField(panel, "العنوان", address, 25, 95, 430);
            AddField(panel, "رقم الهاتف", phone, 25, 165, 430);
            AddField(panel, "عبارة أسفل الفاتورة", footer, 25, 235, 430);
            AddField(panel, "مسار الشعار", logoPath, 25, 305, 430);
            var choose = UiStyle.Button("اختيار صورة الشعار", 170); choose.Left = 475; choose.Top = 330; choose.Click += (s,e) => ChooseLogo(); panel.Controls.Add(choose);
            preview.Left = 540; preview.Top = 25; preview.Width = 220; preview.Height = 220; preview.SizeMode = PictureBoxSizeMode.Zoom; preview.BorderStyle = BorderStyle.FixedSingle; panel.Controls.Add(preview);
            var save = UiStyle.Button("حفظ إعدادات المتجر", 190); save.Left = 300; save.Top = 420; save.Click += (s,e) => Save(); panel.Controls.Add(save);
            LoadSettings();
        }
        private void AddField(Control p, string caption, Control c, int x, int y, int width)
        {
            var l = new Label { Text = caption, Left = x, Top = y, Width = width, Height = 24, TextAlign = ContentAlignment.MiddleRight, ForeColor = UiStyle.DarkGreen };
            c.Left = x; c.Top = y + 27; c.Width = width; c.Height = 30; p.Controls.Add(l); p.Controls.Add(c);
        }
        private void LoadSettings()
        {
            name.Text = StoreSettingsService.Get("StoreName", "متجري"); address.Text = StoreSettingsService.Get("StoreAddress");
            phone.Text = StoreSettingsService.Get("StorePhone"); footer.Text = StoreSettingsService.Get("InvoiceFooter", "شكراً لتعاملكم معنا");
            logoPath.Text = StoreSettingsService.Get("StoreLogo"); ShowLogo();
        }
        private void ChooseLogo()
        {
            using (var d = new OpenFileDialog { Title = "اختيار شعار المتجر", Filter = "صور|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
            { if (d.ShowDialog(this) != DialogResult.OK) return; try { logoPath.Text = StoreFiles.CopyImage(d.FileName, "store_logo"); ShowLogo(); } catch (Exception ex) { MessageBox.Show(ex.Message); } }
        }
        private void ShowLogo()
        {
            try { string f = StoreFiles.Resolve(logoPath.Text); if (f != null) using (var img = Image.FromFile(f)) preview.Image = new Bitmap(img); else preview.Image = null; } catch { preview.Image = null; }
        }
        private void Save()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { MessageBox.Show("يرجى إدخال اسم المتجر."); return; }
            StoreSettingsService.Set("StoreName", name.Text.Trim()); StoreSettingsService.Set("StoreAddress", address.Text.Trim());
            StoreSettingsService.Set("StorePhone", phone.Text.Trim()); StoreSettingsService.Set("InvoiceFooter", footer.Text.Trim()); StoreSettingsService.Set("StoreLogo", logoPath.Text.Trim());
            AuditService.Log("تعديل إعدادات المتجر", "تم تحديث بيانات المتجر والشعار");
            MessageBox.Show("تم حفظ إعدادات المتجر بنجاح.", "إعدادات المتجر", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK; Close();
        }
    }
}
