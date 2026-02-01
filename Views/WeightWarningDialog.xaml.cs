using System.Windows;

namespace WeighingSystem.Views
{
    public partial class WeightWarningDialog : Window
    {
        public bool? DialogResult { get; private set; }

        public WeightWarningDialog(double currentWeight, double minWeight, double maxWeight)
        {
            InitializeComponent();
            
            // 设置重量信息
            CurrentWeightText.Text = $"当前重量：{currentWeight:F3} kg";
            ValidRangeText.Text = $"合格范围：{minWeight:F3} - {maxWeight:F3} kg";
            
            // 设置键盘快捷键
            KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Y)
                {
                    YesButton_Click(null, null);
                }
                else if (e.Key == System.Windows.Input.Key.N || e.Key == System.Windows.Input.Key.Escape)
                {
                    NoButton_Click(null, null);
                }
            };
            
            // 设置焦点到窗口以便接收键盘事件
            Focusable = true;
            Focus();
        }

        private void YesButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void NoButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        protected override void OnSourceInitialized(System.EventArgs e)
        {
            base.OnSourceInitialized(e);
            
            // 确保窗口显示在最前面并居中
            this.Topmost = true;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }
}