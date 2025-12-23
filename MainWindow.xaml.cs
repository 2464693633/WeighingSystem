using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shell;
using System.Windows.Media;
using WeighingSystem.ViewModels;

namespace WeighingSystem
{
    public partial class MainWindow : Window
    {
        private bool _isSidebarExpanded = true;
        private const double EXPANDED_WIDTH = 220;
        private const double COLLAPSED_WIDTH = 60;

        public MainWindow()
        {
            InitializeComponent();
            MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            MaxWidth = SystemParameters.MaximizedPrimaryScreenWidth;

            StateChanged += (s, e) => UpdateMaxRestoreButton();
            Loaded += (s, e) => UpdateMaxRestoreButton();
            ShowView("Product");
        }

        private void UpdateMaxRestoreButton()
        {
            if (MaxRestoreButton == null) return;
            MaxRestoreButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (IsFromInteractiveControl(e.OriginalSource as DependencyObject))
            {
                return;
            }

            if (e.ClickCount == 2)
            {
                MaxRestoreButton_Click(this, new RoutedEventArgs());
                return;
            }

            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                }
                catch
                {
                }
            }
        }

        private static bool IsFromInteractiveControl(DependencyObject source)
        {
            while (source != null)
            {
                if (source is Button) return true;
                source = VisualTreeHelper.GetParent(source);
            }
            return false;
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            SystemCommands.MinimizeWindow(this);
        }

        private void MaxRestoreButton_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                SystemCommands.RestoreWindow(this);
            }
            else
            {
                SystemCommands.MaximizeWindow(this);
            }
            UpdateMaxRestoreButton();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            SystemCommands.CloseWindow(this);
        }

        private void NavigationButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string viewName)
            {
                ShowView(viewName);
                UpdateButtonSelection(button);
            }
        }

        private void ShowView(string viewName)
        {
            ProductView.Visibility = Visibility.Collapsed;
            WeighingView.Visibility = Visibility.Collapsed;
            StatisticsView.Visibility = Visibility.Collapsed;
            SystemSettingsView.Visibility = Visibility.Collapsed;

            switch (viewName)
            {
                case "Product":
                    ProductView.Visibility = Visibility.Visible;
                    break;
                case "Weighing":
                    WeighingView.Visibility = Visibility.Visible;
                    if (WeighingView.DataContext is ViewModels.WeighingViewModel weighingViewModel)
                    {
                        weighingViewModel.RefreshData();
                    }
                    break;
                case "Statistics":
                    StatisticsView.Visibility = Visibility.Visible;
                    break;
                case "SystemSettings":
                    SystemSettingsView.Visibility = Visibility.Visible;
                    break;
            }
        }

        private void UpdateButtonSelection(Button selectedButton)
        {
            ProductButton.Style = (Style)FindResource("NavigationButtonStyle");
            WeighingButton.Style = (Style)FindResource("NavigationButtonStyle");
            StatisticsButton.Style = (Style)FindResource("NavigationButtonStyle");
            SystemSettingsButton.Style = (Style)FindResource("NavigationButtonStyle");

            selectedButton.Style = (Style)FindResource("SelectedNavigationButtonStyle");
        }

    }
}

