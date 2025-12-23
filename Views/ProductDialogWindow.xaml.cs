using System;
using System.Windows;
using WeighingSystem.Models;

namespace WeighingSystem.Views
{
    public partial class ProductDialogWindow : Window
    {
        public Product Product { get; private set; }
        private Product _originalProduct;

        public ProductDialogWindow(Product product = null)
        {
            InitializeComponent();
            _originalProduct = product;
            
            if (product != null)
            {
                ProductNumberTextBox.Text = product.ProductNumber ?? "";
                ProductNameTextBox.Text = product.ProductName ?? "";
                WeightMinTextBox.Text = product.WeightMin > 0 ? product.WeightMin.ToString() : "";
                WeightMaxTextBox.Text = product.WeightMax > 0 ? product.WeightMax.ToString() : "";
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ProductNameTextBox.Text))
            {
                MessageBox.Show("请输入产品名称！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            double weightMin = 0;
            double weightMax = 0;
            
            if (!string.IsNullOrWhiteSpace(WeightMinTextBox.Text) && !double.TryParse(WeightMinTextBox.Text, out weightMin))
            {
                MessageBox.Show("重量范围最小值格式不正确！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!string.IsNullOrWhiteSpace(WeightMaxTextBox.Text) && !double.TryParse(WeightMaxTextBox.Text, out weightMax))
            {
                MessageBox.Show("重量范围最大值格式不正确！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Product = new Product
            {
                Id = _originalProduct?.Id ?? 0,
                ProductNumber = ProductNumberTextBox.Text.Trim(),
                ProductName = ProductNameTextBox.Text.Trim(),
                WeightMin = weightMin,
                WeightMax = weightMax,
                PersonInCharge = "" // 负责人字段已移除，改为在称重打标界面输入
            };

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}

