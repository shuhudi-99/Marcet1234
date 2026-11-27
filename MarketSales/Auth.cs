using System;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Data.SQLite;

namespace MarketSales
{
    public sealed class AppUser
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Role { get; set; }
    }

    public static class AuthService
    {
        public static void EnsureDefaultAdmin()
        {
            object count = Database.Scalar("SELECT COUNT(*) FROM Users");
            if (Convert.ToInt32(count) == 0)
                Database.Execute("INSERT INTO Users(UserName,PasswordHash,Role,IsActive) VALUES(@u,@p,@r,1)",
                    new SQLiteParameter("@u", "admin"), new SQLiteParameter("@p", HashPassword("admin123")), new SQLiteParameter("@r", "المدير"));
        }

        public static string HashPassword(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            using (var derive = new Rfc2898DeriveBytes(password, salt, 120000))
            {
                byte[] hash = derive.GetBytes(32);
                return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
            }
        }

        private static bool Verify(string password, string stored)
        {
            try
            {
                string[] parts = stored.Split(':');
                byte[] salt = Convert.FromBase64String(parts[0]);
                byte[] expected = Convert.FromBase64String(parts[1]);
                using (var derive = new Rfc2898DeriveBytes(password, salt, 120000))
                {
                    byte[] actual = derive.GetBytes(expected.Length);
                    int diff = 0;
                    for (int i = 0; i < expected.Length; i++) diff |= expected[i] ^ actual[i];
                    return diff == 0;
                }
            }
            catch { return false; }
        }

        public static AppUser Login(string userName, string password)
        {
            var table = Database.Query("SELECT Id,UserName,PasswordHash,Role FROM Users WHERE UserName=@u AND IsActive=1", new SQLiteParameter("@u", userName));
            if (table.Rows.Count == 0 || !Verify(password, Convert.ToString(table.Rows[0]["PasswordHash"]))) return null;
            var authenticated = new AppUser { Id = Convert.ToInt32(table.Rows[0]["Id"]), UserName = Convert.ToString(table.Rows[0]["UserName"]), Role = Convert.ToString(table.Rows[0]["Role"]) };
            AuditService.CurrentUserName = authenticated.UserName;
            AuditService.Log("تسجيل دخول", "دخول المستخدم بصلاحية " + authenticated.Role);
            return authenticated;
        }

        public static void ChangePassword(int userId, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8) throw new ArgumentException("كلمة المرور يجب ألا تقل عن 8 أحرف.");
            Database.Execute("UPDATE Users SET PasswordHash=@p WHERE Id=@id", new SQLiteParameter("@p", HashPassword(newPassword)), new SQLiteParameter("@id", userId));
        }
    }

    public class LoginForm : Form
    {
        public AppUser AuthenticatedUser { get; private set; }
        private readonly TextBox userBox = new TextBox();
        private readonly TextBox passBox = new TextBox();

        public LoginForm()
        {
            Text = "تسجيل الدخول - منظومة مبيعات السوق";
            WindowState = FormWindowState.Maximized; StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            BackColor = Color.FromArgb(235, 245, 238); Font = new Font("Segoe UI", 10F);
            var background = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(235, 245, 238) };
            var card = new Panel { Width = 470, Height = 475, BackColor = Color.White, Padding = new Padding(28) };
            var logo = new PictureBox { Image = UiStyle.CreateBrandImage(), SizeMode = PictureBoxSizeMode.Zoom, Width = 82, Height = 82, Left = 194, Top = 18 };
            var heading = new Label { Text = "منظومة مبيعات السوق", Left = 35, Top = 105, Width = 400, Height = 42, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Color.FromArgb(17, 79, 57) };
            var subtitle = new Label { Text = "تسجيل الدخول إلى لوحة إدارة المتجر", Left = 35, Top = 145, Width = 400, Height = 28, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray };
            var userLabel = new Label { Text = "اسم المستخدم", Left = 45, Top = 190, Width = 370, Height = 25, TextAlign = ContentAlignment.MiddleRight };
            userBox.SetBounds(45, 218, 370, 36); userBox.Text = "admin";
            var passLabel = new Label { Text = "كلمة المرور", Left = 45, Top = 267, Width = 370, Height = 25, TextAlign = ContentAlignment.MiddleRight };
            passBox.SetBounds(45, 295, 370, 36); passBox.UseSystemPasswordChar = true;
            var login = new Button { Text = "دخول إلى المنظومة  ←", Left = 45, Top = 350, Width = 370, Height = 48, BackColor = Color.FromArgb(22, 128, 82), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 11F, FontStyle.Bold), Cursor = Cursors.Hand };
            login.FlatAppearance.BorderSize = 0; login.Click += (s, e) => DoLogin();
            var hint = new Label { Text = "الدخول الأول: admin  |  admin123\nسيُطلب تغيير كلمة المرور عند أول دخول.", Left = 35, Top = 405, Width = 400, Height = 48, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8.5F) };
            passBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) DoLogin(); };
            card.Controls.Add(logo); card.Controls.Add(heading); card.Controls.Add(subtitle); card.Controls.Add(userLabel); card.Controls.Add(userBox); card.Controls.Add(passLabel); card.Controls.Add(passBox); card.Controls.Add(login); card.Controls.Add(hint);
            background.Controls.Add(card);
            background.Resize += (s, e) => { card.Left = Math.Max(12, (background.ClientSize.Width - card.Width) / 2); card.Top = Math.Max(12, (background.ClientSize.Height - card.Height) / 2); };
            Controls.Add(background); background.PerformLayout();
            card.Left = Math.Max(12, (background.ClientSize.Width - card.Width) / 2); card.Top = Math.Max(12, (background.ClientSize.Height - card.Height) / 2);
            AcceptButton = login;
        }

        private void DoLogin()
        {
            var user = AuthService.Login(userBox.Text.Trim(), passBox.Text);
            if (user == null) { MessageBox.Show("اسم المستخدم أو كلمة المرور غير صحيحة، أو أن الحساب موقوف.", "تعذر الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning); passBox.Clear(); passBox.Focus(); return; }
            if (user.UserName == "admin" && passBox.Text == "admin123")
            {
                using (var change = new InitialPasswordForm())
                {
                    if (change.ShowDialog(this) != DialogResult.OK) return;
                    AuthService.ChangePassword(user.Id, change.NewPassword);
                }
            }
            AuditService.CurrentUserName = user.UserName;
            AuthenticatedUser = user; DialogResult = DialogResult.OK; Close();
        }
    }

    public class InitialPasswordForm : Form
    {
        private readonly TextBox first = new TextBox();
        private readonly TextBox confirm = new TextBox();
        public string NewPassword { get { return first.Text; } }
        public InitialPasswordForm()
        {
            Text = "تغيير كلمة المرور الافتراضية"; Width = 440; Height = 270; StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            var label = new Label { Text = "لأمان المنظومة، يجب تغيير كلمة المرور الافتراضية الآن.", Left = 20, Top = 18, Width = 380, Height = 35 };
            var l1 = new Label { Text = "كلمة المرور الجديدة (8 أحرف على الأقل)", Left = 20, Top = 65, Width = 380, Height = 24 };
            first.SetBounds(20, 91, 380, 30); first.UseSystemPasswordChar = true;
            var l2 = new Label { Text = "تأكيد كلمة المرور", Left = 20, Top = 130, Width = 380, Height = 24 };
            confirm.SetBounds(20, 156, 380, 30); confirm.UseSystemPasswordChar = true;
            var save = new Button { Text = "حفظ كلمة المرور", Left = 20, Top = 197, Width = 180, Height = 32, DialogResult = DialogResult.None };
            save.Click += (s,e) => { if (first.Text.Length < 8) { MessageBox.Show("كلمة المرور يجب ألا تقل عن 8 أحرف."); return; } if (first.Text != confirm.Text) { MessageBox.Show("كلمتا المرور غير متطابقتين."); return; } DialogResult = DialogResult.OK; Close(); };
            Controls.Add(label); Controls.Add(l1); Controls.Add(first); Controls.Add(l2); Controls.Add(confirm); Controls.Add(save); AcceptButton = save;
        }
    }

    public class UsersForm : Form
    {
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox user = new TextBox();
        private readonly TextBox password = new TextBox();
        private readonly ComboBox role = new ComboBox();
        private readonly CheckBox active = new CheckBox();
        private int selectedId;

        public UsersForm()
        {
            Text = "إدارة المستخدمين والصلاحيات"; Width = 850; Height = 570; StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true; BackColor = Color.FromArgb(242,248,244); Font = new Font("Segoe UI", 10F);
            var form = new Panel { Dock = DockStyle.Top, Height = 170, Padding = new Padding(12), BackColor = Color.White };
            AddField(form, "اسم المستخدم", user, 15, 15, 190);
            password.UseSystemPasswordChar = true; AddField(form, "كلمة المرور (للتعيين أو التغيير)", password, 220, 15, 240);
            role.DropDownStyle = ComboBoxStyle.DropDownList; role.Items.AddRange(new object[] { "المدير", "الكاشير", "المحاسب" }); role.SelectedIndex = 1; AddField(form, "الدور", role, 475, 15, 150);
            active.Text = "الحساب نشط"; active.Checked = true; active.SetBounds(640, 48, 150, 30); form.Controls.Add(active);
            var save = MakeButton("حفظ مستخدم", 15, 105); save.Click += (s,e) => SaveUser(); form.Controls.Add(save);
            var clear = MakeButton("جديد / تفريغ", 150, 105); clear.Click += (s,e) => ClearForm(); form.Controls.Add(clear);
            var change = MakeButton("تغيير كلمة المرور", 285, 105); change.Click += (s,e) => ChangeSelectedPassword(); form.Controls.Add(change);
            var disable = MakeButton("إيقاف / تفعيل", 465, 105); disable.Click += (s,e) => ToggleSelected(); form.Controls.Add(disable);
            grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.BackgroundColor = Color.White; grid.RowHeadersVisible = false;
            grid.SelectionChanged += (s,e) => LoadSelection(); Controls.Add(grid); Controls.Add(form); RefreshGrid();
        }

        private void AddField(Control parent, string caption, Control input, int x, int y, int width)
        {
            var label = new Label { Text = caption, Left = x, Top = y, Width = width, Height = 24 }; input.SetBounds(x, y + 27, width, 31); parent.Controls.Add(label); parent.Controls.Add(input);
        }
        private Button MakeButton(string text, int x, int y) { return new Button { Text = text, Left = x, Top = y, Width = 130, Height = 36, BackColor = Color.FromArgb(27,132,87), ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; }
        private void RefreshGrid() { grid.DataSource = Database.Query("SELECT Id AS 'المعرف',UserName AS 'اسم المستخدم',Role AS 'الصلاحية',CASE IsActive WHEN 1 THEN 'نشط' ELSE 'موقوف' END AS 'الحالة' FROM Users ORDER BY Id"); if(grid.Columns.Contains("المعرف")) grid.Columns["المعرف"].Visible = false; }
        private void LoadSelection() { if (grid.CurrentRow == null) return; selectedId = Convert.ToInt32(grid.CurrentRow.Cells["المعرف"].Value); user.Text = Convert.ToString(grid.CurrentRow.Cells["اسم المستخدم"].Value); role.SelectedItem = Convert.ToString(grid.CurrentRow.Cells["الصلاحية"].Value); active.Checked = Convert.ToString(grid.CurrentRow.Cells["الحالة"].Value) == "نشط"; password.Clear(); }
        private void ClearForm() { selectedId = 0; user.Clear(); password.Clear(); role.SelectedIndex = 1; active.Checked = true; grid.ClearSelection(); }
        private void SaveUser()
        {
            if (string.IsNullOrWhiteSpace(user.Text)) { MessageBox.Show("أدخل اسم المستخدم."); return; }
            try
            {
                if (selectedId == 0)
                {
                    if (password.Text.Length < 8) { MessageBox.Show("كلمة المرور للمستخدم الجديد يجب ألا تقل عن 8 أحرف."); return; }
                    Database.Execute("INSERT INTO Users(UserName,PasswordHash,Role,IsActive) VALUES(@u,@p,@r,@a)", new SQLiteParameter("@u",user.Text.Trim()),new SQLiteParameter("@p",AuthService.HashPassword(password.Text)),new SQLiteParameter("@r",role.Text),new SQLiteParameter("@a",active.Checked?1:0));
                }
                else
                {
                    object oldRole = Database.Scalar("SELECT Role FROM Users WHERE Id=" + selectedId);
                    object oldActive = Database.Scalar("SELECT IsActive FROM Users WHERE Id=" + selectedId);
                    bool removingActiveManager = Convert.ToString(oldRole) == "المدير" && Convert.ToInt32(oldActive) == 1 && (role.Text != "المدير" || !active.Checked);
                    if (removingActiveManager && Convert.ToInt32(Database.Scalar("SELECT COUNT(*) FROM Users WHERE Role='المدير' AND IsActive=1")) <= 1)
                    { MessageBox.Show("لا يمكن تغيير صلاحية أو إيقاف آخر حساب مدير نشط."); return; }
                    Database.Execute("UPDATE Users SET UserName=@u,Role=@r,IsActive=@a WHERE Id=@id",new SQLiteParameter("@u",user.Text.Trim()),new SQLiteParameter("@r",role.Text),new SQLiteParameter("@a",active.Checked?1:0),new SQLiteParameter("@id",selectedId));
                }
                RefreshGrid(); ClearForm(); MessageBox.Show("تم حفظ بيانات المستخدم.");
            }
            catch (Exception ex) { MessageBox.Show("تعذر الحفظ: " + ex.Message); }
        }
        private void ChangeSelectedPassword()
        {
            if (selectedId == 0) { MessageBox.Show("اختر مستخدماً أولاً."); return; }
            if (password.Text.Length < 8) { MessageBox.Show("أدخل كلمة مرور جديدة لا تقل عن 8 أحرف في خانة كلمة المرور."); return; }
            AuthService.ChangePassword(selectedId,password.Text); password.Clear(); MessageBox.Show("تم تغيير كلمة المرور.");
        }
        private void ToggleSelected()
        {
            if (selectedId == 0) return;
            string selectedRole = role.Text;
            if (selectedRole == "المدير" && active.Checked)
            {
                object managers = Database.Scalar("SELECT COUNT(*) FROM Users WHERE Role='المدير' AND IsActive=1");
                if (Convert.ToInt32(managers) <= 1) { MessageBox.Show("لا يمكن إيقاف آخر حساب مدير نشط."); return; }
            }
            if (MessageBox.Show("هل تريد تغيير حالة هذا الحساب؟", "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Database.Execute("UPDATE Users SET IsActive=@a WHERE Id=@id",new SQLiteParameter("@a",active.Checked?0:1),new SQLiteParameter("@id",selectedId)); RefreshGrid();
        }
    }
}
