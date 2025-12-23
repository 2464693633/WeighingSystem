using System.Windows;
using WeighingSystem.Models;

namespace WeighingSystem.Views
{
    public partial class CustomerDialogWindow : Window
    {
        public Customer Customer { get; private set; }
        private Customer _originalCustomer;

        public CustomerDialogWindow(Customer customer = null)
        {
            InitializeComponent();
            _originalCustomer = customer;
            
            if (customer != null)
            {
                CustomerNameTextBox.Text = customer.CustomerName ?? "";
                OriginTextBox.Text = customer.Origin ?? "";
                CompanyTextBox.Text = customer.Company ?? "";
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            Customer = new Customer
            {
                Id = _originalCustomer?.Id ?? 0,
                OrderNumber = "", // 订单编号字段已移除，改为在称重打标界面输入
                CustomerName = CustomerNameTextBox.Text.Trim(),
                Origin = OriginTextBox.Text.Trim(),
                Company = CompanyTextBox.Text.Trim()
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

