using System.Data.SQLite;
using WeighingSystem.Database;

namespace WeighingSystem.Repositories
{
    public class SettingsRepository
    {
        public double GetSmallScaleMin()
        {
            return GetSetting("SmallScaleMin", 24.0);
        }

        public double GetSmallScaleMax()
        {
            return GetSetting("SmallScaleMax", 26.0);
        }

        public void SetSmallScaleMin(double value)
        {
            SetSetting("SmallScaleMin", value.ToString());
        }

        public void SetSmallScaleMax(double value)
        {
            SetSetting("SmallScaleMax", value.ToString());
        }

        public double GetLargeScaleMin()
        {
            return GetSetting("LargeScaleMin", 0.0);
        }

        public double GetLargeScaleMax()
        {
            return GetSetting("LargeScaleMax", 0.0);
        }

        public void SetLargeScaleMin(double value)
        {
            SetSetting("LargeScaleMin", value.ToString());
        }

        public void SetLargeScaleMax(double value)
        {
            SetSetting("LargeScaleMax", value.ToString());
        }

        private double GetSetting(string key, double defaultValue)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT SettingValue FROM Settings WHERE SettingKey=@Key";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Key", key);
                    var result = command.ExecuteScalar();
                    if (result != null && double.TryParse(result.ToString(), out double value))
                    {
                        return value;
                    }
                }
            }
            return defaultValue;
        }

        private void SetSetting(string key, string value)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "INSERT OR REPLACE INTO Settings (SettingKey, SettingValue) VALUES (@Key, @Value)";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Key", key);
                    command.Parameters.AddWithValue("@Value", value);
                    command.ExecuteNonQuery();
                }
            }
        }

        // 串口设置相关方法
        public string GetSmallPortName()
        {
            return GetSettingString("SmallPortName", "COM1");
        }

        public void SetSmallPortName(string portName)
        {
            SetSetting("SmallPortName", portName);
        }

        public string GetLargePortName()
        {
            return GetSettingString("LargePortName", "COM2");
        }

        public void SetLargePortName(string portName)
        {
            SetSetting("LargePortName", portName);
        }

        public bool GetAutoConnectSmall()
        {
            return GetSettingString("AutoConnectSmall", "false") == "true";
        }

        public void SetAutoConnectSmall(bool autoConnect)
        {
            SetSetting("AutoConnectSmall", autoConnect ? "true" : "false");
        }

        public bool GetAutoConnectLarge()
        {
            return GetSettingString("AutoConnectLarge", "false") == "true";
        }

        public void SetAutoConnectLarge(bool autoConnect)
        {
            SetSetting("AutoConnectLarge", autoConnect ? "true" : "false");
        }

        // 打印机设置相关方法
        public string GetPrinterName()
        {
            return GetSettingString("PrinterName", "");
        }

        public void SetPrinterName(string printerName)
        {
            SetSetting("PrinterName", printerName ?? "");
        }

        // 纸箱重量范围设置相关方法
        public double GetBoxWeightMin()
        {
            return GetSetting("BoxWeightMin", 0.0);
        }

        public void SetBoxWeightMin(double value)
        {
            SetSetting("BoxWeightMin", value.ToString());
        }

        public double GetBoxWeightMax()
        {
            return GetSetting("BoxWeightMax", 0.0);
        }

        public void SetBoxWeightMax(double value)
        {
            SetSetting("BoxWeightMax", value.ToString());
        }

        private string GetSettingString(string key, string defaultValue)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT SettingValue FROM Settings WHERE SettingKey=@Key";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Key", key);
                    var result = command.ExecuteScalar();
                    if (result != null)
                    {
                        return result.ToString();
                    }
                }
            }
            return defaultValue;
        }
    }
}

