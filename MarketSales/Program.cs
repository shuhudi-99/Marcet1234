using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace MarketSales
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ar-LY");
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("ar-LY");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Database.Initialize();
                AuthService.EnsureDefaultAdmin();
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                    Application.Run(new MainForm(login.AuthenticatedUser));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("تعذر تشغيل المنظومة:\n" + ex.Message, "خطأ تشغيل",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
