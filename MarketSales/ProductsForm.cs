using System;
using System.Drawing;
using System.Data.SQLite;
using System.Windows.Forms;
using System.IO;

namespace MarketSales
{
    public class ProductsForm : Form
    {
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox nameBox = new TextBox(), barcodeBox = new TextBox(), categoryBox = new TextBox(), imagePathBox = new TextBox();
        private readonly NumericUpDown buyBox = new NumericUpDown(), sellBox = new NumericUpDown(), qtyBox = new NumericUpDown(), minBox = new NumericUpDown();
        private int selectedId = 0;
        private readonly PictureBox imagePreview = new PictureBox();

        public ProductsForm()
        {
            Text = "إدارة المنتجات والمخزون"; RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Size = new Size(1080, 680); MinimumSize = new Size(820, 540); AutoScaleMode = AutoScaleMode.Dpi; AutoScroll = true;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10F);
            Build();
            LoadProducts();
        }

        private void Build()
        {
            var editor = new Panel { Dock = DockStyle.Top, Height = 175, BackColor = Color.White, Padding = new Padding(12) };
            AddField(editor, "اسم المنتج", nameBox, 15, 10, 220);
            AddField(editor, "الباركود", barcodeBox, 255, 10, 180);
            AddField(editor, "التصنيف", categoryBox, 455, 10, 180);
            SetupMoney(buyBox); SetupMoney(sellBox); SetupMoney(qtyBox); SetupMoney(minBox);
            AddField(editor, "سعر الشراء", buyBox, 15, 82, 140);
            AddField(editor, "سعر البيع", sellBox, 170, 82, 140);
            AddField(editor, "الكمية", qtyBox, 325, 82, 130);
            AddField(editor, "حد التنبيه", minBox, 470, 82, 130);
            AddField(editor, "صورة المنتج", imagePathBox, 650, 10, 240);
            var chooseImage = MakeButton("اختيار صورة", 900, 35, UiStyle.Green);
            chooseImage.Click += (s, e) => ChooseProductImage(); editor.Controls.Add(chooseImage);
            imagePreview.Left = 970; imagePreview.Top = 82; imagePreview.Width = 90; imagePreview.Height = 75;
            imagePreview.SizeMode = PictureBoxSizeMode.Zoom; imagePreview.BorderStyle = BorderStyle.FixedSingle; editor.Controls.Add(imagePreview);
            var save = MakeButton("＋ حفظ المنتج", 650, 90, UiStyle.Green);
            save.Click += (s, e) => SaveProduct();
            var clear = MakeButton("مسح الحقول", 810, 90, Color.FromArgb(100, 116, 139));
            clear.Click += (s, e) => Clear();
            editor.Controls.Add(save); editor.Controls.Add(clear);
            Controls.Add(editor);

            grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White; grid.SelectionChanged += (s, e) => SelectRow();
            Controls.Add(grid);
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 55 };
            var del = MakeButton("حذف المنتج المحدد", 15, 5, Color.FromArgb(220, 38, 38));
            del.Click += (s, e) => DeleteProduct();
            bottom.Controls.Add(del); Controls.Add(bottom);
        }

        private void SetupMoney(NumericUpDown n) { n.DecimalPlaces = 2; n.Maximum = 100000000; n.Width = 125; }
        private void AddField(Control parent, string caption, Control input, int x, int y, int width)
        {
            var label = new Label { Text = caption, Left = x, Top = y, Width = width, Height = 23, TextAlign = ContentAlignment.MiddleRight };
            input.Left = x; input.Top = y + 25; input.Width = width; input.Height = 29;
            parent.Controls.Add(label); parent.Controls.Add(input);
        }
        private Button MakeButton(string text, int x, int y, Color color)
        {
            return new Button { Text = text, Left = x, Top = y, Width = 145, Height = 38, BackColor = color, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5F) };
        }
        private void LoadProducts()
        {
            grid.DataSource = Database.Query("SELECT Id, Barcode AS 'الباركود', Name AS 'اسم المنتج', Category AS 'التصنيف', PurchasePrice AS 'سعر الشراء', SalePrice AS 'سعر البيع', Quantity AS 'الكمية', MinimumQuantity AS 'حد التنبيه', ImagePath AS 'ملف الصورة' FROM Products WHERE IsActive=1 ORDER BY Id DESC");
            if (grid.Columns["Id"] != null) grid.Columns["Id"].Visible = false;
        }
        private void SaveProduct()
        {
            if (string.IsNullOrWhiteSpace(nameBox.Text)) { MessageBox.Show("يرجى إدخال اسم المنتج."); return; }
            try
            {
                if (selectedId == 0)
                    Database.Execute(@"INSERT INTO Products(Barcode,Name,Category,PurchasePrice,SalePrice,Quantity,MinimumQuantity,ImagePath,CreatedAt)
VALUES(@b,@n,@c,@p,@s,@q,@m,@img,@d)",
                        new SQLiteParameter("@b", string.IsNullOrWhiteSpace(barcodeBox.Text) ? (object)DBNull.Value : barcodeBox.Text.Trim()),
                        new SQLiteParameter("@n", nameBox.Text.Trim()), new SQLiteParameter("@c", categoryBox.Text.Trim()),
                        new SQLiteParameter("@p", buyBox.Value), new SQLiteParameter("@s", sellBox.Value),
                        new SQLiteParameter("@q", qtyBox.Value), new SQLiteParameter("@m", minBox.Value), new SQLiteParameter("@img", imagePathBox.Text.Trim()),
                        new SQLiteParameter("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
                else
                    Database.Execute(@"UPDATE Products SET Barcode=@b,Name=@n,Category=@c,PurchasePrice=@p,SalePrice=@s,Quantity=@q,MinimumQuantity=@m,ImagePath=@img WHERE Id=@id",
                        new SQLiteParameter("@b", string.IsNullOrWhiteSpace(barcodeBox.Text) ? (object)DBNull.Value : barcodeBox.Text.Trim()),
                        new SQLiteParameter("@n", nameBox.Text.Trim()), new SQLiteParameter("@c", categoryBox.Text.Trim()),
                        new SQLiteParameter("@p", buyBox.Value), new SQLiteParameter("@s", sellBox.Value),
                        new SQLiteParameter("@q", qtyBox.Value), new SQLiteParameter("@m", minBox.Value), new SQLiteParameter("@img", imagePathBox.Text.Trim()), new SQLiteParameter("@id", selectedId));
                Clear(); LoadProducts();
            }
            catch (Exception ex) { MessageBox.Show("تعذر حفظ المنتج. تأكد من عدم تكرار الباركود.\n" + ex.Message); }
        }
        private void SelectRow()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.Cells["Id"].Value == null) return;
            selectedId = Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);
            var t = Database.Query("SELECT * FROM Products WHERE Id=" + selectedId);
            if (t.Rows.Count == 0) return;
            var r = t.Rows[0];
            barcodeBox.Text = Convert.ToString(r["Barcode"]); nameBox.Text = Convert.ToString(r["Name"]); categoryBox.Text = Convert.ToString(r["Category"]);
            buyBox.Value = Convert.ToDecimal(r["PurchasePrice"]); sellBox.Value = Convert.ToDecimal(r["SalePrice"]);
            qtyBox.Value = Convert.ToDecimal(r["Quantity"]); minBox.Value = Convert.ToDecimal(r["MinimumQuantity"]); imagePathBox.Text = Convert.ToString(r["ImagePath"]); ShowProductImage();
        }
        private void DeleteProduct()
        {
            if (selectedId == 0) return;
            if (MessageBox.Show("هل تريد حذف المنتج؟", "تأكيد", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try { Database.Execute("UPDATE Products SET IsActive=0 WHERE Id=@id", new SQLiteParameter("@id", selectedId)); Clear(); LoadProducts(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
        private void ChooseProductImage()
        {
            using (var dialog = new OpenFileDialog { Title = "اختيار صورة المنتج", Filter = "صور|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { imagePathBox.Text = StoreFiles.CopyImage(dialog.FileName, "product"); ShowProductImage(); }
                catch (Exception ex) { MessageBox.Show("تعذر إضافة الصورة: " + ex.Message); }
            }
        }
        private void ShowProductImage()
        {
            try
            {
                string path = StoreFiles.Resolve(imagePathBox.Text);
                if (path == null) { imagePreview.Image = null; return; }
                using (var img = Image.FromFile(path)) imagePreview.Image = new Bitmap(img);
            }
            catch { imagePreview.Image = null; }
        }
        private void Clear()
        {
            selectedId = 0; barcodeBox.Clear(); nameBox.Clear(); categoryBox.Clear(); imagePathBox.Clear(); imagePreview.Image = null;
            buyBox.Value = sellBox.Value = qtyBox.Value = minBox.Value = 0; grid.ClearSelection();
        }
    }
}
