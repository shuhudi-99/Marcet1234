using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace MarketSales
{
    public class SuppliersForm : Form
    {
        private readonly TextBox nameBox = UiStyle.Box(220), phoneBox = UiStyle.Box(150), addressBox = UiStyle.Box(240), notesBox = UiStyle.Box(220);
        private readonly DataGridView grid = UiStyle.Grid();
        private int selectedId;
        public SuppliersForm()
        {
            Text = "إدارة الموردين"; RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Size = new Size(1000, 650); StartPosition = FormStartPosition.CenterParent; BackColor = UiStyle.Pale; Font = new Font("Segoe UI", 9.5F); AutoScaleMode = AutoScaleMode.Dpi; AutoScroll = true;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 125, Padding = new Padding(10), FlowDirection = FlowDirection.RightToLeft, WrapContents = true };
            bar.Controls.Add(UiStyle.Caption("اسم المورد")); bar.Controls.Add(nameBox); bar.Controls.Add(UiStyle.Caption("الهاتف")); bar.Controls.Add(phoneBox);
            bar.Controls.Add(UiStyle.Caption("العنوان")); bar.Controls.Add(addressBox); bar.Controls.Add(UiStyle.Caption("ملاحظات")); bar.Controls.Add(notesBox);
            var save = UiStyle.Button("حفظ المورد"); save.Click += (s, e) => Save(); bar.Controls.Add(save);
            var clear = UiStyle.Button("جديد", 85); clear.Click += (s, e) => Clear(); bar.Controls.Add(clear);
            var del = UiStyle.Button("حذف", 85); del.BackColor = Color.Firebrick; del.Click += (s, e) => Delete(); bar.Controls.Add(del);
            Controls.Add(grid); Controls.Add(bar); grid.CellClick += (s, e) => SelectRow(); LoadRows();
        }
        private void LoadRows() { grid.DataSource = Database.Query("SELECT Id AS 'الرقم',Name AS 'اسم المورد',Phone AS 'الهاتف',Address AS 'العنوان',Notes AS 'ملاحظات' FROM Suppliers ORDER BY Id DESC"); }
        private void SelectRow() { if (grid.CurrentRow == null) return; selectedId = Convert.ToInt32(grid.CurrentRow.Cells["الرقم"].Value); nameBox.Text = Convert.ToString(grid.CurrentRow.Cells["اسم المورد"].Value); phoneBox.Text = Convert.ToString(grid.CurrentRow.Cells["الهاتف"].Value); addressBox.Text = Convert.ToString(grid.CurrentRow.Cells["العنوان"].Value); notesBox.Text = Convert.ToString(grid.CurrentRow.Cells["ملاحظات"].Value); }
        private void Save()
        {
            if (string.IsNullOrWhiteSpace(nameBox.Text)) { MessageBox.Show("يرجى إدخال اسم المورد."); return; }
            if (selectedId == 0) Database.Execute("INSERT INTO Suppliers(Name,Phone,Address,Notes,CreatedAt) VALUES(@n,@p,@a,@x,@d)", new SQLiteParameter("@n", nameBox.Text.Trim()), new SQLiteParameter("@p", phoneBox.Text.Trim()), new SQLiteParameter("@a", addressBox.Text.Trim()), new SQLiteParameter("@x", notesBox.Text.Trim()), new SQLiteParameter("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
            else Database.Execute("UPDATE Suppliers SET Name=@n,Phone=@p,Address=@a,Notes=@x WHERE Id=@id", new SQLiteParameter("@n", nameBox.Text.Trim()), new SQLiteParameter("@p", phoneBox.Text.Trim()), new SQLiteParameter("@a", addressBox.Text.Trim()), new SQLiteParameter("@x", notesBox.Text.Trim()), new SQLiteParameter("@id", selectedId));
            Clear(); LoadRows();
        }
        private void Delete() { if (selectedId == 0) return; if (MessageBox.Show("هل تريد حذف المورد المحدد؟", "تأكيد", MessageBoxButtons.YesNo) != DialogResult.Yes) return; try { Database.Execute("DELETE FROM Suppliers WHERE Id=@id", new SQLiteParameter("@id", selectedId)); Clear(); LoadRows(); } catch { MessageBox.Show("لا يمكن حذف مورد مرتبط بعمليات شراء."); } }
        private void Clear() { selectedId = 0; nameBox.Clear(); phoneBox.Clear(); addressBox.Clear(); notesBox.Clear(); }
    }

    public class PurchasesForm : Form
    {
        private readonly ComboBox supplier = new ComboBox(), product = new ComboBox(), payment = new ComboBox();
        private readonly NumericUpDown quantity = new NumericUpDown(), cost = new NumericUpDown(), paid = new NumericUpDown();
        private readonly TextBox reference = UiStyle.Box(180);
        private readonly DataGridView grid = UiStyle.Grid();
        public PurchasesForm()
        {
            Text = "تسجيل المشتريات"; RightToLeft = RightToLeft.Yes; RightToLeftLayout = true; Size = new Size(1050, 650); StartPosition = FormStartPosition.CenterParent; BackColor = UiStyle.Pale; Font = new Font("Segoe UI", 9.5F); AutoScaleMode = AutoScaleMode.Dpi; AutoScroll = true;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 155, Padding = new Padding(12), FlowDirection = FlowDirection.RightToLeft, WrapContents = true };
            supplier.Width = 190; supplier.DropDownStyle = ComboBoxStyle.DropDownList; product.Width = 220; product.DropDownStyle = ComboBoxStyle.DropDownList;
            quantity.Width = 100; quantity.DecimalPlaces = 2; quantity.Minimum = 0.01M; quantity.Maximum = 1000000; quantity.Value = 1;
            cost.Width = 120; cost.DecimalPlaces = 2; cost.Maximum = 100000000;
            paid.Width = 120; paid.DecimalPlaces = 2; paid.Maximum = 100000000;
            payment.Width = 145; payment.DropDownStyle = ComboBoxStyle.DropDownList; payment.Items.AddRange(new object[] { "نقداً", "بطاقة مصرفية", "تحويل مصرفي" }); payment.SelectedIndex = 0;
            AddField(bar, "المورد", supplier); AddField(bar, "الصنف", product); AddField(bar, "الكمية", quantity); AddField(bar, "تكلفة الوحدة د.ل", cost); AddField(bar, "المدفوع د.ل", paid); AddField(bar, "طريقة الدفع", payment); AddField(bar, "رقم المرجع", reference);
            var save = UiStyle.Button("حفظ فاتورة الشراء", 175); save.Click += (s, e) => SavePurchase(); bar.Controls.Add(save);
            Controls.Add(grid); Controls.Add(bar); LoadLists(); LoadRows();
        }
        private void AddField(FlowLayoutPanel bar, string caption, Control control) { bar.Controls.Add(UiStyle.Caption(caption)); bar.Controls.Add(control); }
        private void LoadLists()
        {
            var suppliers = Database.Query("SELECT Id,Name FROM Suppliers ORDER BY Name"); supplier.DataSource = suppliers; supplier.DisplayMember = "Name"; supplier.ValueMember = "Id";
            var products = Database.Query("SELECT Id,Name FROM Products WHERE IsActive=1 ORDER BY Name"); product.DataSource = products; product.DisplayMember = "Name"; product.ValueMember = "Id";
        }
        private void SavePurchase()
        {
            if (supplier.SelectedValue == null || product.SelectedValue == null) { MessageBox.Show("أضف مورداً وصنفاً أولاً."); return; }
            decimal total = quantity.Value * cost.Value;
            if (total <= 0 || paid.Value > total) { MessageBox.Show("تحقق من تكلفة الشراء والمبلغ المدفوع."); return; }
            using (var c = Database.Open()) using (var t = c.BeginTransaction())
            {
                try
                {
                    string no = "PUR-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"); int pid = Convert.ToInt32(product.SelectedValue);
                    string pname = Convert.ToString(product.Text);
                    using (var cmd = new SQLiteCommand("INSERT INTO Purchases(PurchaseNo,SupplierId,Subtotal,Total,Paid,Remaining,PaymentMethod,PaymentReference,CreatedAt) VALUES(@n,@s,@v,@v,@p,@r,@m,@ref,@d); SELECT last_insert_rowid();", c, t))
                    {
                        cmd.Parameters.AddWithValue("@n", no); cmd.Parameters.AddWithValue("@s", Convert.ToInt32(supplier.SelectedValue)); cmd.Parameters.AddWithValue("@v", total); cmd.Parameters.AddWithValue("@p", paid.Value); cmd.Parameters.AddWithValue("@r", total - paid.Value); cmd.Parameters.AddWithValue("@m", Convert.ToString(payment.SelectedItem)); cmd.Parameters.AddWithValue("@ref", reference.Text.Trim()); cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        long id = Convert.ToInt64(cmd.ExecuteScalar());
                        using (var item = new SQLiteCommand("INSERT INTO PurchaseItems(PurchaseId,ProductId,ProductName,Quantity,UnitCost,LineTotal) VALUES(@i,@p,@n,@q,@c,@l)", c, t)) { item.Parameters.AddWithValue("@i", id); item.Parameters.AddWithValue("@p", pid); item.Parameters.AddWithValue("@n", pname); item.Parameters.AddWithValue("@q", quantity.Value); item.Parameters.AddWithValue("@c", cost.Value); item.Parameters.AddWithValue("@l", total); item.ExecuteNonQuery(); }
                        using (var stock = new SQLiteCommand("UPDATE Products SET Quantity=Quantity+@q,PurchasePrice=@c WHERE Id=@id", c, t)) { stock.Parameters.AddWithValue("@q", quantity.Value); stock.Parameters.AddWithValue("@c", cost.Value); stock.Parameters.AddWithValue("@id", pid); stock.ExecuteNonQuery(); }
                    }
                    t.Commit(); AuditService.Log("فاتورة شراء", "رقم الفاتورة: " + no + " | الإجمالي: " + total.ToString("N2") + " د.ل"); MessageBox.Show("تم تسجيل فاتورة الشراء وتحديث المخزون."); paid.Value = 0; reference.Clear(); LoadRows();
                }
                catch (Exception ex) { t.Rollback(); MessageBox.Show("تعذر حفظ الشراء: " + ex.Message); }
            }
        }
        private void LoadRows() { grid.DataSource = Database.Query("SELECT p.PurchaseNo AS 'رقم فاتورة الشراء',s.Name AS 'المورد',p.Total AS 'الإجمالي د.ل',p.Paid AS 'المدفوع د.ل',p.Remaining AS 'المتبقي د.ل',p.PaymentMethod AS 'طريقة الدفع',p.CreatedAt AS 'التاريخ' FROM Purchases p LEFT JOIN Suppliers s ON s.Id=p.SupplierId ORDER BY p.Id DESC"); }
    }

    public class ReturnsForm : Form
    {
        private readonly TextBox invoice = UiStyle.Box(220), reason = UiStyle.Box(260);
        private readonly NumericUpDown returnQty = new NumericUpDown();
        private readonly DataGridView grid = UiStyle.Grid();
        private readonly Label info = new Label { AutoSize = true, ForeColor = UiStyle.DarkGreen, Padding = new Padding(8) };
        public ReturnsForm()
        {
            Text = "مرتجعات المبيعات"; RightToLeft = RightToLeft.Yes; RightToLeftLayout = true; Size = new Size(1050, 650); StartPosition = FormStartPosition.CenterParent; BackColor = UiStyle.Pale; Font = new Font("Segoe UI", 9.5F); AutoScaleMode = AutoScaleMode.Dpi; AutoScroll = true;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 105, Padding = new Padding(12), FlowDirection = FlowDirection.RightToLeft, WrapContents = true };
            bar.Controls.Add(UiStyle.Caption("رقم فاتورة البيع")); bar.Controls.Add(invoice); var load = UiStyle.Button("عرض الأصناف"); load.Click += (s, e) => LoadInvoice(); bar.Controls.Add(load);
            bar.Controls.Add(UiStyle.Caption("كمية الإرجاع")); returnQty.Width = 100; returnQty.DecimalPlaces = 2; returnQty.Minimum = 0.01M; returnQty.Maximum = 100000; returnQty.Value = 1; bar.Controls.Add(returnQty);
            bar.Controls.Add(UiStyle.Caption("سبب الإرجاع")); bar.Controls.Add(reason); var save = UiStyle.Button("تسجيل المرتجع", 150); save.Click += (s, e) => SaveReturn(); bar.Controls.Add(save);
            Controls.Add(grid); Controls.Add(info); Controls.Add(bar);
        }
        private void LoadInvoice()
        {
            grid.DataSource = Database.Query(@"SELECT si.ProductId AS ProductId,si.ProductName AS 'الصنف',si.Quantity-IFNULL((SELECT SUM(ri.Quantity) FROM ReturnItems ri JOIN Returns r ON r.Id=ri.ReturnId WHERE r.SaleId=si.SaleId AND ri.ProductId=si.ProductId),0) AS 'الكمية المتبقية للإرجاع',si.UnitPrice AS 'سعر الوحدة د.ل'
FROM SaleItems si JOIN Sales s ON s.Id=si.SaleId WHERE s.InvoiceNo=@no AND si.Quantity>IFNULL((SELECT SUM(ri.Quantity) FROM ReturnItems ri JOIN Returns r ON r.Id=ri.ReturnId WHERE r.SaleId=si.SaleId AND ri.ProductId=si.ProductId),0)", new SQLiteParameter("@no", invoice.Text.Trim()));
            if (grid.Columns["ProductId"] != null) grid.Columns["ProductId"].Visible = false;
            info.Text = grid.Rows.Count == 0 ? "لم يتم العثور على أصناف قابلة للإرجاع لهذه الفاتورة." : "اختر الصنف المراد إرجاعه ثم أدخل الكمية.";
        }
        private void SaveReturn()
        {
            if (grid.CurrentRow == null) { MessageBox.Show("اعرض فاتورة واختر صنفاً أولاً."); return; }
            int pid = Convert.ToInt32(grid.CurrentRow.Cells["ProductId"].Value); string pname = Convert.ToString(grid.CurrentRow.Cells["الصنف"].Value);
            decimal available = Convert.ToDecimal(grid.CurrentRow.Cells["الكمية المتبقية للإرجاع"].Value), price = Convert.ToDecimal(grid.CurrentRow.Cells["سعر الوحدة د.ل"].Value);
            if (returnQty.Value > available) { MessageBox.Show("كمية الإرجاع أكبر من الكمية المسموح بها."); return; }
            using (var c = Database.Open()) using (var t = c.BeginTransaction())
            {
                try
                {
                    long saleId; using (var find = new SQLiteCommand("SELECT Id FROM Sales WHERE InvoiceNo=@n", c, t)) { find.Parameters.AddWithValue("@n", invoice.Text.Trim()); object v = find.ExecuteScalar(); if (v == null) throw new Exception("رقم الفاتورة غير صحيح."); saleId = Convert.ToInt64(v); }
                    decimal total = returnQty.Value * price; string no = "RET-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"); long returnId;
                    using (var cmd = new SQLiteCommand("INSERT INTO Returns(ReturnNo,SaleId,Total,Reason,CreatedAt) VALUES(@n,@s,@t,@r,@d); SELECT last_insert_rowid();", c, t)) { cmd.Parameters.AddWithValue("@n", no); cmd.Parameters.AddWithValue("@s", saleId); cmd.Parameters.AddWithValue("@t", total); cmd.Parameters.AddWithValue("@r", reason.Text.Trim()); cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")); returnId = Convert.ToInt64(cmd.ExecuteScalar()); }
                    using (var item = new SQLiteCommand("INSERT INTO ReturnItems(ReturnId,ProductId,ProductName,Quantity,UnitPrice,LineTotal) VALUES(@r,@p,@n,@q,@u,@t)", c, t)) { item.Parameters.AddWithValue("@r", returnId); item.Parameters.AddWithValue("@p", pid); item.Parameters.AddWithValue("@n", pname); item.Parameters.AddWithValue("@q", returnQty.Value); item.Parameters.AddWithValue("@u", price); item.Parameters.AddWithValue("@t", total); item.ExecuteNonQuery(); }
                    using (var stock = new SQLiteCommand("UPDATE Products SET Quantity=Quantity+@q WHERE Id=@p", c, t)) { stock.Parameters.AddWithValue("@q", returnQty.Value); stock.Parameters.AddWithValue("@p", pid); stock.ExecuteNonQuery(); }
                    t.Commit(); AuditService.Log("مرتجع مبيعات", "رقم المرتجع: " + no + " | فاتورة البيع: " + invoice.Text.Trim() + " | القيمة: " + total.ToString("N2") + " د.ل"); MessageBox.Show("تم تسجيل المرتجع وإعادة الكمية إلى المخزون. قيمة المرتجع: " + total.ToString("N2") + " د.ل"); LoadInvoice();
                }
                catch (Exception ex) { t.Rollback(); MessageBox.Show("تعذر تسجيل المرتجع: " + ex.Message); }
            }
        }
    }
}
