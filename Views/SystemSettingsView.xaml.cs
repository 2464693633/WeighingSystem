using System.Windows;
using System.Windows.Controls;
using WeighingSystem.ViewModels;

namespace WeighingSystem.Views
{
    public partial class SystemSettingsView : UserControl
    {
        private SystemSettingsViewModel _viewModel;
        private WeighingViewModel _weighingViewModel;

        public SystemSettingsView()
        {
            InitializeComponent();
            Loaded += SystemSettingsView_Loaded;
        }

        private void SystemSettingsView_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel = DataContext as SystemSettingsViewModel;
            if (_viewModel != null)
            {
                // 获取WeighingView的ViewModel
                var mainWindow = Application.Current.MainWindow as MainWindow;
                if (mainWindow != null)
                {
                    var weighingView = mainWindow.FindName("WeighingView") as WeighingView;
                    if (weighingView != null)
                    {
                        _weighingViewModel = weighingView.DataContext as WeighingViewModel;
                        if (_weighingViewModel != null)
                        {
                            // 连接事件
                            _viewModel.SmallPortDataReceived += (s, data) => _weighingViewModel.HandleSmallScaleData(data);
                            _viewModel.LargePortDataReceived += (s, data) => _weighingViewModel.HandleLargeScaleData(data);
                            _viewModel.SmallConnectedChanged += (s, connected) => _weighingViewModel.UpdateSmallConnected(connected);
                            _viewModel.LargeConnectedChanged += (s, connected) => _weighingViewModel.UpdateLargeConnected(connected);
                        }
                    }
                }
            }
        }
    }
}
