using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using WeighingSystem.Models;
using WeighingSystem.Services;

namespace WeighingSystem.Views
{
    public partial class PrintPreviewWindow : Window
    {
        private Bitmap _previewBitmap;
        private LargeScaleRecord _record;
        private Product _product;
        private Customer _customer;
        private string _orderNumber;
        private string _boxNumber;
        private string _totalBoxes;
        private DateTime _weighDate;
        private string _remarks;
        private string _company;
        private string _printerName;
        private PrintService _printService;

        public PrintPreviewWindow(LargeScaleRecord record, Product product, Customer customer = null,
            string orderNumber = null, string boxNumber = null, string totalBoxes = null,
            DateTime? weighDate = null, string remarks = null, string company = null, string printerName = null)
        {
            InitializeComponent();
            _record = record;
            _product = product;
            _customer = customer;
            _orderNumber = orderNumber ?? "";
            _boxNumber = boxNumber ?? "";
            _totalBoxes = totalBoxes ?? "";
            _weighDate = weighDate ?? DateTime.Now;
            _remarks = remarks ?? "";
            _company = company ?? "";
            _printerName = printerName;
            _printService = new PrintService();
            if (!string.IsNullOrEmpty(_printerName))
            {
                _printService.SetPrinterName(_printerName);
            }
            LoadPreview();
        }

        private void LoadPreview()
        {
            try
            {
                _previewBitmap = _printService.GeneratePreviewImage(_record, _product, _customer,
                    _orderNumber, _boxNumber, _totalBoxes, _weighDate, _remarks, _company);
                
                // 将Bitmap转换为WPF的BitmapSource
                PreviewImage.Source = ConvertBitmap(_previewBitmap);
                StatusText.Text = $"预览已生成 - 尺寸: {_previewBitmap.Width}x{_previewBitmap.Height} 像素";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"生成预览失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "预览生成失败";
            }
        }

        private BitmapSource ConvertBitmap(Bitmap bitmap)
        {
            IntPtr hBitmap = bitmap.GetHbitmap();
            BitmapSource bitmapSource = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            
            // 释放资源
            DeleteObject(hBitmap);
            return bitmapSource;
        }

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_previewBitmap == null) return;

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "PNG图片|*.png|JPEG图片|*.jpg|所有文件|*.*",
                DefaultExt = "png",
                FileName = $"Label_{_record?.Id}_{DateTime.Now:yyyyMMddHHmmss}"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    System.Drawing.Imaging.ImageFormat format = System.Drawing.Imaging.ImageFormat.Png;
                    if (saveDialog.FilterIndex == 2)
                    {
                        format = System.Drawing.Imaging.ImageFormat.Jpeg;
                    }

                    _previewBitmap.Save(saveDialog.FileName, format);
                    MessageBox.Show($"图片已保存到:\n{saveDialog.FileName}", "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    StatusText.Text = $"已保存: {Path.GetFileName(saveDialog.FileName)}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void PrintButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 确认打印
                var result = MessageBox.Show("确定要打印标签吗？", "打印确认", 
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    StatusText.Text = "正在打印...";
                    
                    _printService.PrintLabel(
                        _record,
                        _product,
                        _customer,
                        _orderNumber,
                        _boxNumber,
                        _totalBoxes,
                        _weighDate,
                        _remarks,
                        _company,
                        _printerName);
                    
                    // 显示成功提示，3秒后自动恢复
                    StatusText.Text = "✓ 打印成功！";
                    StatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Green);
                    
                    var timer = new System.Windows.Threading.DispatcherTimer();
                    timer.Interval = TimeSpan.FromSeconds(3);
                    timer.Tick += (s, args) =>
                    {
                        timer.Stop();
                        StatusText.Text = "打印预览";
                        StatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Gray);
                    };
                    timer.Start();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打印失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = $"打印失败: {ex.Message}";
            }
        }


        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _previewBitmap?.Dispose();
            base.OnClosed(e);
        }
    }
}

