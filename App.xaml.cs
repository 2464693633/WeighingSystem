using System.Windows;
using WeighingSystem.Database;

namespace WeighingSystem
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            try
            {
                string connectionString = DatabaseContext.ConnectionString;
                System.Diagnostics.Debug.WriteLine($"应用启动：数据库已初始化，连接字符串: {connectionString}");
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"应用启动时数据库初始化失败: {ex.Message}");
                MessageBox.Show($"数据库初始化失败: {ex.Message}\n\n应用程序可能无法正常工作。", 
                    "数据库错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

