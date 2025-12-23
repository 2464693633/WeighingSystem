using System.Windows.Controls;
using WeighingSystem.ViewModels;

namespace WeighingSystem.Views
{
    public partial class WeighingView : UserControl
    {
        public WeighingView()
        {
            InitializeComponent();
            this.Loaded += WeighingView_Loaded;
        }

        private void WeighingView_Loaded(object sender, System.Windows.RoutedEventArgs e)
        {
            // 页面加载时刷新数据
            if (DataContext is WeighingViewModel viewModel)
            {
                viewModel.RefreshData();
            }
        }
    }
}

