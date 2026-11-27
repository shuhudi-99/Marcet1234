using System;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace MarketSales
{
    public static class Database
    {
        private static readonly string DataDirectory =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        private static readonly string DbPath = Path.Combine(DataDirectory, "MarketSales.db");
        public static string DatabaseFilePath { get { return DbPath; } }
        private static readonly string ConnectionString =
            "Data Source=" + DbPath + ";Version=3;Foreign Keys=True;";

        public static SQLiteConnection Open()
        {
            var connection = new SQLiteConnection(ConnectionString);
            connection.Open();
            using (var command = new SQLiteCommand("PRAGMA foreign_keys = ON;", connection))
                command.ExecuteNonQuery();
            return connection;
        }

        public static void Initialize()
        {
            Directory.CreateDirectory(DataDirectory);
            using (var connection = Open())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
CREATE TABLE IF NOT EXISTS Products(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 Barcode TEXT UNIQUE,
 Name TEXT NOT NULL,
 Category TEXT,
 PurchasePrice REAL NOT NULL DEFAULT 0,
 SalePrice REAL NOT NULL DEFAULT 0,
 Quantity REAL NOT NULL DEFAULT 0,
 MinimumQuantity REAL NOT NULL DEFAULT 0,
 IsActive INTEGER NOT NULL DEFAULT 1,
 ImagePath TEXT,
 CreatedAt TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Customers(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 Name TEXT NOT NULL,
 Phone TEXT,
 Address TEXT,
 CreatedAt TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Sales(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 InvoiceNo TEXT NOT NULL UNIQUE,
 CustomerId INTEGER,
 Subtotal REAL NOT NULL,
 Discount REAL NOT NULL DEFAULT 0,
 Total REAL NOT NULL,
 Paid REAL NOT NULL DEFAULT 0,
 Remaining REAL NOT NULL DEFAULT 0,
 PaymentMethod TEXT NOT NULL DEFAULT 'نقداً',
 PaymentReference TEXT,
 CreatedAt TEXT NOT NULL,
 FOREIGN KEY(CustomerId) REFERENCES Customers(Id)
);
CREATE TABLE IF NOT EXISTS SaleItems(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 SaleId INTEGER NOT NULL,
 ProductId INTEGER NOT NULL,
 ProductName TEXT NOT NULL,
 Quantity REAL NOT NULL,
 UnitPrice REAL NOT NULL,
 LineTotal REAL NOT NULL,
 FOREIGN KEY(SaleId) REFERENCES Sales(Id),
 FOREIGN KEY(ProductId) REFERENCES Products(Id)
);
CREATE TABLE IF NOT EXISTS Suppliers(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 Name TEXT NOT NULL,
 Phone TEXT,
 Address TEXT,
 Notes TEXT,
 CreatedAt TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Purchases(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 PurchaseNo TEXT NOT NULL UNIQUE,
 SupplierId INTEGER,
 Subtotal REAL NOT NULL,
 Discount REAL NOT NULL DEFAULT 0,
 Total REAL NOT NULL,
 Paid REAL NOT NULL DEFAULT 0,
 Remaining REAL NOT NULL DEFAULT 0,
 PaymentMethod TEXT NOT NULL DEFAULT 'نقداً',
 PaymentReference TEXT,
 CreatedAt TEXT NOT NULL,
 FOREIGN KEY(SupplierId) REFERENCES Suppliers(Id)
);
CREATE TABLE IF NOT EXISTS PurchaseItems(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 PurchaseId INTEGER NOT NULL,
 ProductId INTEGER NOT NULL,
 ProductName TEXT NOT NULL,
 Quantity REAL NOT NULL,
 UnitCost REAL NOT NULL,
 LineTotal REAL NOT NULL,
 FOREIGN KEY(PurchaseId) REFERENCES Purchases(Id),
 FOREIGN KEY(ProductId) REFERENCES Products(Id)
);
CREATE TABLE IF NOT EXISTS Returns(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 ReturnNo TEXT NOT NULL UNIQUE,
 SaleId INTEGER NOT NULL,
 Total REAL NOT NULL,
 Reason TEXT,
 CreatedAt TEXT NOT NULL,
 FOREIGN KEY(SaleId) REFERENCES Sales(Id)
);
CREATE TABLE IF NOT EXISTS ReturnItems(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 ReturnId INTEGER NOT NULL,
 ProductId INTEGER NOT NULL,
 ProductName TEXT NOT NULL,
 Quantity REAL NOT NULL,
 UnitPrice REAL NOT NULL,
 LineTotal REAL NOT NULL,
 FOREIGN KEY(ReturnId) REFERENCES Returns(Id),
 FOREIGN KEY(ProductId) REFERENCES Products(Id)
);
CREATE TABLE IF NOT EXISTS Expenses(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 Title TEXT NOT NULL,
 Amount REAL NOT NULL,
 Notes TEXT,
 CreatedAt TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Users(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 UserName TEXT NOT NULL UNIQUE,
 PasswordHash TEXT NOT NULL,
 Role TEXT NOT NULL,
 IsActive INTEGER NOT NULL DEFAULT 1
);
CREATE TABLE IF NOT EXISTS AuditLog(
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 UserName TEXT NOT NULL,
 Action TEXT NOT NULL,
 Details TEXT,
 CreatedAt TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS StoreSettings(
 SettingKey TEXT PRIMARY KEY,
 SettingValue TEXT
);
CREATE INDEX IF NOT EXISTS IX_AuditLog_Date ON AuditLog(CreatedAt);
CREATE INDEX IF NOT EXISTS IX_Products_Name ON Products(Name);
CREATE INDEX IF NOT EXISTS IX_Sales_Date ON Sales(CreatedAt);";
                command.ExecuteNonQuery();
            }
            // ترقية قواعد البيانات المنشأة بالإصدارات السابقة دون فقد البيانات.
            EnsureColumn("Sales", "PaymentMethod", "TEXT NOT NULL DEFAULT 'نقداً'");
            EnsureColumn("Sales", "PaymentReference", "TEXT");
            EnsureColumn("Products", "ImagePath", "TEXT");
        }

        private static void EnsureColumn(string table, string column, string definition)
        {
            using (var connection = Open())
            using (var command = new SQLiteCommand("PRAGMA table_info(" + table + ");", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                    if (string.Equals(Convert.ToString(reader["name"]), column, StringComparison.OrdinalIgnoreCase)) return;
            }
            Execute("ALTER TABLE " + table + " ADD COLUMN " + column + " " + definition);
        }

        public static DataTable Query(string sql, params SQLiteParameter[] parameters)
        {
            using (var connection = Open())
            using (var command = new SQLiteCommand(sql, connection))
            {
                if (parameters != null) command.Parameters.AddRange(parameters);
                using (var adapter = new SQLiteDataAdapter(command))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        public static int Execute(string sql, params SQLiteParameter[] parameters)
        {
            using (var connection = Open())
            using (var command = new SQLiteCommand(sql, connection))
            {
                if (parameters != null) command.Parameters.AddRange(parameters);
                int affected = command.ExecuteNonQuery();
                string normalized = (sql ?? string.Empty).TrimStart();
                string action = normalized.StartsWith("INSERT", StringComparison.OrdinalIgnoreCase) ? "إضافة" :
                    normalized.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase) ? "تعديل" :
                    normalized.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase) ? "حذف" : null;
                if (affected > 0 && action != null && !normalized.StartsWith("INSERT INTO AuditLog", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        using (var audit = new SQLiteCommand("INSERT INTO AuditLog(UserName,Action,Details,CreatedAt) VALUES(@u,@a,@d,@t)", connection))
                        {
                            audit.Parameters.AddWithValue("@u", AuditService.CurrentUserName);
                            audit.Parameters.AddWithValue("@a", action);
                            audit.Parameters.AddWithValue("@d", normalized.Length > 500 ? normalized.Substring(0, 500) : normalized);
                            audit.Parameters.AddWithValue("@t", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                            audit.ExecuteNonQuery();
                        }
                    }
                    catch { /* تعذر تسجيل الأثر لا يجب أن يلغي العملية التجارية المنفذة. */ }
                }
                return affected;
            }
        }

        public static object Scalar(string sql)
        {
            using (var connection = Open())
            using (var command = new SQLiteCommand(sql, connection))
                return command.ExecuteScalar();
        }
    }
}


namespace MarketSales
{
    public static class AuditService
    {
        public static string CurrentUserName = "النظام";
        public static void Log(string action, string details)
        {
            try
            {
                using (var connection = Database.Open())
                using (var command = new SQLiteCommand("INSERT INTO AuditLog(UserName,Action,Details,CreatedAt) VALUES(@u,@a,@d,@t)", connection))
                {
                    command.Parameters.AddWithValue("@u", CurrentUserName);
                    command.Parameters.AddWithValue("@a", action ?? "عملية");
                    command.Parameters.AddWithValue("@d", details ?? string.Empty);
                    command.Parameters.AddWithValue("@t", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    command.ExecuteNonQuery();
                }
            }
            catch { /* السجل المساند لا يوقف عمليات البيع أو الشراء. */ }
        }
    }
}
