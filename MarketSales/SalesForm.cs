using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace MarketSales
{
    public class SalesForm : Form
    {
        private readonly TextBox search = new TextBox();
        private readonly DataGridView products = new DataGridView(), cart = new DataGridView();
        private readonly NumericUpDown qty = new NumericUpDown(), discount = new NumericUpDown(), paid = new NumericUpDown();
        private readonly ComboBox paymentMethod = new ComboBox();
        private readonly TextBox paymentReference = new TextBox();
        private readonly Label totalLabel = new Label();
        private DataTable cartTable;

        public SalesForm()
        {
            Text = "نقطة البيع";
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Size = new Size(1100, 680); MinimumSize = new Size(850, 550); AutoScaleMode = AutoScaleMode.Dpi; AutoScroll = true;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10F);
            Build();
            LoadProducts();
        }

        private void Build()
        {
            var left = new Panel { Dock = DockStyle.Left, Width = 480, Padding = new Padding(12), BackColor = Color.White };
            var findLabel = new Label { Text = "ابحث عن منتج بالاسم أو الباركود", Dock = DockStyle.Top, Height = 28, TextAlign = ContentAlignment.MiddleRight };
            search.Dock = DockStyle.Top; search.Height = 32;
            search.TextChanged += (s, e) => LoadProducts();
            // قارئ الباركود USB/Bluetooth يعمل غالباً كلوحة مفاتيح ويرسل Enter بعد الرمز.
            search.KeyDown += Search_KeyDown;
            products.Dock = DockStyle.Fill; products.ReadOnly = true; products.AllowUserToAddRows = false;
            products.SelectionMode = DataGridViewSelectionMode.FullRowSelect; products.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            products.RowHeadersVisible = false; products.CellDoubleClick += (s, e) => AddSelected();
            var add = new Button { Text = "إضافة للسلة  ＋", Dock = DockStyle.Bottom, Height = 42, BackColor = UiStyle.Green, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            add.Click += (s, e) => AddSelected();
            left.Controls.Add(products); left.Controls.Add(add); left.Controls.Add(search); left.Controls.Add(findLabel);
            Controls.Add(left);

            cartTable = new DataTable();
            cartTable.Columns.Add("ProductId", typeof(int)); cartTable.Columns.Add("المنتج", typeof(string));
            cartTable.Columns.Add("الكمية", typeof(decimal)); cartTable.Columns.Add("السعر", typeof(decimal)); cartTable.Columns.Add("الإجمالي", typeof(decimal));
            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };
            var header = new Label { Text = "فاتورة بيع جديدة", Dock = DockStyle.Top, Height = 50, Font = new Font("Segoe UI", 18, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight };
            cart.Dock = DockStyle.Fill; cart.DataSource = cartTable; cart.AllowUserToAddRows = false; cart.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            cart.RowHeadersVisible = false;
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 180, BackColor = Color.White };
            discount.DecimalPlaces = 2; discount.Maximum = 10000000; discount.Width = 120;
            paid.DecimalPlaces = 2; paid.Maximum = 10000000; paid.Width = 120;
            qty.DecimalPlaces = 2; qty.Minimum = 0.01M; qty.Maximum = 100000; qty.Value = 1; qty.Width = 100;
            AddFooterField(footer, "الخصم (د.ل)", discount, 15);
            AddFooterField(footer, "المدفوع (د.ل)", paid, 145);
            paymentMethod.DropDownStyle = ComboBoxStyle.DropDownList; paymentMethod.Width = 145;
            paymentMethod.Items.AddRange(new object[] { "نقداً", "بطاقة مصرفية", "تحويل مصرفي" }); paymentMethod.SelectedIndex = 0;
            AddFooterField(footer, "طريقة الدفع", paymentMethod, 285);
            paymentReference.Width = 150; AddFooterField(footer, "رقم المرجع (اختياري)", paymentReference, 455);
            totalLabel.Text = "الإجمالي: 0.00 د.ل"; totalLabel.Left = 330; totalLabel.Top = 12; totalLabel.Width = 260; totalLabel.Height = 38;
            totalLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            var remove = new Button { Text = "حذف سطر", Left = 15, Top = 72, Width = 115, Height = 36 };
            remove.Click += (s, e) => { if (cart.CurrentRow != null) cartTable.Rows.RemoveAt(cart.CurrentRow.Index); UpdateTotal(); };
            var save = new Button { Text = "حفظ وإتمام البيع", Left = 150, Top = 72, Width = 190, Height = 42, BackColor = UiStyle.Green, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            save.Click += (s, e) => CompleteSale();
            footer.Controls.Add(totalLabel); footer.Controls.Add(remove); footer.Controls.Add(save);
            footer.Height = 220; remove.Top = 145; save.Top = 140; totalLabel.Top = 145;
            right.Controls.Add(cart); right.Controls.Add(footer); right.Controls.Add(header);
            Controls.Add(right);
            discount.ValueChanged += (s, e) => UpdateTotal();
            paid.ValueChanged += (s, e) => UpdateTotal();
        }

        private void AddFooterField(Control parent, string caption, Control control, int x)
        {
            var label = new Label { Text = caption, Left = x, Top = 12, Width = 120, Height = 24 };
            control.Left = x; control.Top = 37;
            parent.Controls.Add(label); parent.Controls.Add(control);
        }
        private void LoadProducts()
        {
            products.DataSource = Database.Query(@"SELECT Id,Name AS 'المنتج',Barcode AS 'الباركود',SalePrice AS 'السعر',Quantity AS 'المتوفر'
FROM Products WHERE IsActive=1 AND (Name LIKE @q OR IFNULL(Barcode,'') LIKE @q) ORDER BY Name",
                new SQLiteParameter("@q", "%" + search.Text.Trim() + "%"));
            if (products.Columns["Id"] != null) products.Columns["Id"].Visible = false;
        }
        private void Search_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            string code = search.Text.Trim();
            if (string.IsNullOrWhiteSpace(code)) return;

            // مطابقة تامة أولاً حتى لا تتم إضافة منتج مشابه بالاسم أو بجزء من الرمز.
            DataTable match = Database.Query(
                "SELECT Id,Name,SalePrice,Quantity FROM Products WHERE IsActive=1 AND Barcode=@code LIMIT 1",
                new SQLiteParameter("@code", code));
            if (match.Rows.Count == 0)
            {
                MessageBox.Show("لم يتم العثور على منتج بهذا الباركود. تأكد من تسجيل الباركود في بطاقة المنتج.",
                    "باركود غير مسجل", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                search.SelectAll();
                search.Focus();
                return;
            }

            DataRow product = match.Rows[0];
            AddProductToCart(Convert.ToInt32(product["Id"]), Convert.ToString(product["Name"]),
                Convert.ToDecimal(product["SalePrice"]), Convert.ToDecimal(product["Quantity"]));
            search.Clear();
            LoadProducts();
            search.Focus();
        }

        private void AddSelected()
        {
            if (products.CurrentRow == null) return;
            AddProductToCart(
                Convert.ToInt32(products.CurrentRow.Cells["Id"].Value),
                Convert.ToString(products.CurrentRow.Cells["المنتج"].Value),
                Convert.ToDecimal(products.CurrentRow.Cells["السعر"].Value),
                Convert.ToDecimal(products.CurrentRow.Cells["المتوفر"].Value));
        }

        private void AddProductToCart(int id, string name, decimal price, decimal available)
        {
            if (available <= 0) { MessageBox.Show("الكمية غير متوفرة في المخزون."); return; }
            foreach (DataRow row in cartTable.Rows)
            {
                if (Convert.ToInt32(row["ProductId"]) == id)
                {
                    decimal newQty = Convert.ToDecimal(row["الكمية"]) + qty.Value;
                    if (newQty > available) { MessageBox.Show("الكمية المطلوبة أكبر من المتوفر."); return; }
                    row["الكمية"] = newQty;
                    row["الإجمالي"] = newQty * Convert.ToDecimal(row["السعر"]);
                    UpdateTotal();
                    return;
                }
            }
            cartTable.Rows.Add(id, name, qty.Value, price, qty.Value * price);
            UpdateTotal();
        }
        private decimal Subtotal()
        {
            decimal sum = 0;
            foreach (DataRow row in cartTable.Rows) sum += Convert.ToDecimal(row["الإجمالي"]);
            return sum;
        }
        private decimal Total() { return Math.Max(0, Subtotal() - discount.Value); }
        private void UpdateTotal() { totalLabel.Text = "الإجمالي: " + Total().ToString("N2") + " د.ل"; }
        private void CompleteSale()
        {
            if (cartTable.Rows.Count == 0) { MessageBox.Show("أضف منتجات إلى الفاتورة أولاً."); return; }
            if (discount.Value > Subtotal()) { MessageBox.Show("الخصم لا يمكن أن يتجاوز قيمة الفاتورة."); return; }
            if (paid.Value > Total()) { MessageBox.Show("المبلغ المدفوع أكبر من الإجمالي."); return; }

            using (var connection = Database.Open())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    string invoice = "INV-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
                    decimal total = Total();
                    using (var cmd = new SQLiteCommand(@"INSERT INTO Sales(InvoiceNo,Subtotal,Discount,Total,Paid,Remaining,PaymentMethod,PaymentReference,CreatedAt)
VALUES(@no,@sub,@dis,@tot,@paid,@rem,@method,@reference,@date); SELECT last_insert_rowid();", connection, transaction))
                    {
                        cmd.Parameters.AddWithValue("@no", invoice); cmd.Parameters.AddWithValue("@sub", Subtotal());
                        cmd.Parameters.AddWithValue("@dis", discount.Value); cmd.Parameters.AddWithValue("@tot", total);
                        cmd.Parameters.AddWithValue("@paid", paid.Value); cmd.Parameters.AddWithValue("@rem", total - paid.Value);
                        cmd.Parameters.AddWithValue("@method", Convert.ToString(paymentMethod.SelectedItem)); cmd.Parameters.AddWithValue("@reference", paymentReference.Text.Trim());
                        cmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        long saleId = (long)cmd.ExecuteScalar();
                        foreach (DataRow row in cartTable.Rows)
                        {
                            int productId = Convert.ToInt32(row["ProductId"]);
                            decimal q = Convert.ToDecimal(row["الكمية"]), price = Convert.ToDecimal(row["السعر"]);
                            using (var item = new SQLiteCommand(@"INSERT INTO SaleItems(SaleId,ProductId,ProductName,Quantity,UnitPrice,LineTotal)
VALUES(@sid,@pid,@name,@q,@price,@line)", connection, transaction))
                            {
                                item.Parameters.AddWithValue("@sid", saleId); item.Parameters.AddWithValue("@pid", productId);
                                item.Parameters.AddWithValue("@name", Convert.ToString(row["المنتج"]));
                                item.Parameters.AddWithValue("@q", q); item.Parameters.AddWithValue("@price", price); item.Parameters.AddWithValue("@line", q * price);
                                item.ExecuteNonQuery();
                            }
                            using (var stock = new SQLiteCommand("UPDATE Products SET Quantity=Quantity-@q WHERE Id=@id AND Quantity>=@q", connection, transaction))
                            {
                                stock.Parameters.AddWithValue("@q", q); stock.Parameters.AddWithValue("@id", productId);
                                if (stock.ExecuteNonQuery() != 1) throw new Exception("تغير المخزون أثناء البيع. أعد المحاولة.");
                            }
                        }
                    }
                    transaction.Commit();
                    AuditService.Log("فاتورة بيع", "رقم الفاتورة: " + invoice + " | الإجمالي: " + total.ToString("N2") + " د.ل | الدفع: " + Convert.ToString(paymentMethod.SelectedItem));
                    MessageBox.Show("تم حفظ الفاتورة بنجاح.\nرقم الفاتورة: " + invoice, "تم البيع", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    PrintInvoice(invoice);
                    cartTable.Clear(); discount.Value = paid.Value = 0; paymentReference.Clear(); paymentMethod.SelectedIndex = 0; UpdateTotal(); LoadProducts();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("لم تكتمل عملية البيع وتم التراجع عن الحفظ.\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void PrintInvoice(string invoiceNo)
        {
            ReceiptPrinter.PreviewAndPrint(invoiceNo, this);
        }
    }
}
