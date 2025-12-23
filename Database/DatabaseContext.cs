using System;
using System.Data.SQLite;
using System.IO;
using WeighingSystem.Models;

namespace WeighingSystem.Database
{
    public class DatabaseContext
    {
        private static string _connectionString;
        private static string _dbPath = "WeighingSystem.db";

        static DatabaseContext()
        {
            _connectionString = $"Data Source={_dbPath};Version=3;";
            InitializeDatabase();
        }

        public static string ConnectionString => _connectionString;

        private static void InitializeDatabase()
        {
            try
            {
                if (!File.Exists(_dbPath))
                {
                    SQLiteConnection.CreateFile(_dbPath);
                    System.Diagnostics.Debug.WriteLine($"数据库文件已创建: {_dbPath}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"数据库文件已存在: {_dbPath}");
                }

                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    System.Diagnostics.Debug.WriteLine("数据库连接已打开");

                    string createProductTable = @"
                        CREATE TABLE IF NOT EXISTS Products (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ProductNumber TEXT,
                            ProductName TEXT NOT NULL,
                            WeightMin REAL,
                            WeightMax REAL,
                            PersonInCharge TEXT,
                            ProductWeight REAL,
                            Batch TEXT,
                            CustomerName TEXT,
                            Remarks TEXT,
                            CreateTime DATETIME DEFAULT CURRENT_TIMESTAMP
                        )";
                    
                    string[] alterColumns = {
                        "ALTER TABLE Products ADD COLUMN ProductNumber TEXT",
                        "ALTER TABLE Products ADD COLUMN WeightMin REAL",
                        "ALTER TABLE Products ADD COLUMN WeightMax REAL",
                        "ALTER TABLE Products ADD COLUMN PersonInCharge TEXT"
                    };
                    
                    foreach (string alterSql in alterColumns)
                    {
                        try
                        {
                            using (var alterCommand = new SQLiteCommand(alterSql, connection))
                            {
                                alterCommand.ExecuteNonQuery();
                            }
                        }
                        catch
                        {
                        }
                    }
                    
                    string createCustomerTable = @"
                        CREATE TABLE IF NOT EXISTS Customers (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            OrderNumber TEXT,
                            CustomerName TEXT,
                            Origin TEXT,
                            Company TEXT,
                            CreateTime DATETIME DEFAULT CURRENT_TIMESTAMP
                        )";

                    string createSmallScaleTable = @"
                        CREATE TABLE IF NOT EXISTS SmallScaleRecords (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ProductId INTEGER,
                            ProductName TEXT,
                            Weight REAL NOT NULL,
                            CorrectedWeight REAL,
                            IsQualified INTEGER NOT NULL,
                            WeighTime DATETIME NOT NULL,
                            CorrectedTime DATETIME,
                            OriginalWeight TEXT,
                            FOREIGN KEY (ProductId) REFERENCES Products(Id)
                        )";

                    string createLargeScaleTable = @"
                        CREATE TABLE IF NOT EXISTS LargeScaleRecords (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            ProductId INTEGER,
                            ProductName TEXT,
                            TotalWeight REAL NOT NULL,
                            CorrectedWeight REAL,
                            IsQualified INTEGER NOT NULL,
                            WeighTime DATETIME NOT NULL,
                            CorrectedTime DATETIME,
                            OriginalWeight TEXT,
                            Quantity INTEGER,
                            CaseNo TEXT,
                            OrderNumber TEXT,
                            CustomerName TEXT,
                            PersonInCharge TEXT,
                            Company TEXT,
                            BoxNumber TEXT,
                            TotalBoxes TEXT,
                            Remarks TEXT,
                            LabelDate DATETIME,
                            FOREIGN KEY (ProductId) REFERENCES Products(Id)
                        )";

                    string createSettingsTable = @"
                        CREATE TABLE IF NOT EXISTS Settings (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            SettingKey TEXT UNIQUE NOT NULL,
                            SettingValue TEXT
                        )";

                    using (var command = new SQLiteCommand(connection))
                    {
                        command.CommandText = createProductTable;
                        command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine("Products表已创建/检查完成");
                        
                        command.CommandText = createCustomerTable;
                        command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine("Customers表已创建/检查完成");

                        command.CommandText = createSmallScaleTable;
                        command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine("SmallScaleRecords表已创建/检查完成");

                        command.CommandText = createLargeScaleTable;
                        command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine("LargeScaleRecords表已创建/检查完成");

                        string[] alterLargeColumns =
                        {
                            "ALTER TABLE LargeScaleRecords ADD COLUMN OrderNumber TEXT",
                            "ALTER TABLE LargeScaleRecords ADD COLUMN CustomerName TEXT",
                            "ALTER TABLE LargeScaleRecords ADD COLUMN Company TEXT",
                            "ALTER TABLE LargeScaleRecords ADD COLUMN BoxNumber TEXT",
                            "ALTER TABLE LargeScaleRecords ADD COLUMN TotalBoxes TEXT",
                            "ALTER TABLE LargeScaleRecords ADD COLUMN Remarks TEXT",
                            "ALTER TABLE LargeScaleRecords ADD COLUMN LabelDate DATETIME",
                            "ALTER TABLE LargeScaleRecords ADD COLUMN PersonInCharge TEXT"
                        };

                        foreach (string alterSql in alterLargeColumns)
                        {
                            try
                            {
                                using (var alterCommand = new SQLiteCommand(alterSql, connection))
                                {
                                    alterCommand.ExecuteNonQuery();
                                }
                            }
                            catch
                            {
                            }
                        }

                        string[] createIndexes =
                        {
                            "CREATE INDEX IF NOT EXISTS idx_small_product_time ON SmallScaleRecords(ProductId, WeighTime DESC)",
                            "CREATE INDEX IF NOT EXISTS idx_small_time ON SmallScaleRecords(WeighTime DESC)",
                            "CREATE INDEX IF NOT EXISTS idx_large_product_time ON LargeScaleRecords(ProductId, WeighTime DESC)",
                            "CREATE INDEX IF NOT EXISTS idx_large_time ON LargeScaleRecords(WeighTime DESC)"
                        };
                        foreach (string idxSql in createIndexes)
                        {
                            try
                            {
                                using (var idxCmd = new SQLiteCommand(idxSql, connection))
                                {
                                    idxCmd.ExecuteNonQuery();
                                }
                            }
                            catch
                            {
                            }
                        }

                        command.CommandText = createSettingsTable;
                        command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine("Settings表已创建/检查完成");

                    command.CommandText = "INSERT OR IGNORE INTO Settings (SettingKey, SettingValue) VALUES ('SmallScaleMin', '0'), ('SmallScaleMax', '100'), ('LargeScaleMin', '0'), ('LargeScaleMax', '100')";
                    command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine("默认设定值已初始化");
                    }

                    System.Diagnostics.Debug.WriteLine("数据库初始化完成！");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"数据库初始化失败: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"堆栈跟踪: {ex.StackTrace}");
                throw; // 重新抛出异常
            }
        }
    }
}

