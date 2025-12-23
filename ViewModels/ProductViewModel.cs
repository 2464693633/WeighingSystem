using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeighingSystem.Models;
using WeighingSystem.Repositories;
using WeighingSystem.Views;

namespace WeighingSystem.ViewModels
{
    public class ProductViewModel : ObservableObject
    {
        private readonly ProductRepository _productRepository;
        private readonly CustomerRepository _customerRepository;
        private Product _selectedProduct;
        private Customer _selectedCustomer;

        public ObservableCollection<Product> Products { get; set; }
        public ObservableCollection<Customer> Customers { get; set; }

        // 分页（产品）
        private int _productCurrentPage = 1;
        private int _productPageSize = 20;
        private int _productTotalCount;

        public int ProductCurrentPage
        {
            get => _productCurrentPage;
            set
            {
                if (SetProperty(ref _productCurrentPage, value))
                {
                    LoadProducts();
                }
            }
        }

        public int ProductPageSize
        {
            get => _productPageSize;
            set
            {
                if (SetProperty(ref _productPageSize, value))
                {
                    ProductCurrentPage = 1;
                    LoadProducts();
                }
            }
        }

        public int ProductTotalCount
        {
            get => _productTotalCount;
            private set => SetProperty(ref _productTotalCount, value);
        }

        public int ProductTotalPages => ProductPageSize <= 0 ? 1 : System.Math.Max(1, (int)System.Math.Ceiling(ProductTotalCount / (double)ProductPageSize));

        public ICommand ProductFirstPageCommand { get; }
        public ICommand ProductPrevPageCommand { get; }
        public ICommand ProductNextPageCommand { get; }
        public ICommand ProductLastPageCommand { get; }

        // 分页（客户）
        private int _customerCurrentPage = 1;
        private int _customerPageSize = 20;
        private int _customerTotalCount;

        public int CustomerCurrentPage
        {
            get => _customerCurrentPage;
            set
            {
                if (SetProperty(ref _customerCurrentPage, value))
                {
                    LoadCustomers();
                }
            }
        }

        public int CustomerPageSize
        {
            get => _customerPageSize;
            set
            {
                if (SetProperty(ref _customerPageSize, value))
                {
                    CustomerCurrentPage = 1;
                    LoadCustomers();
                }
            }
        }

        public int CustomerTotalCount
        {
            get => _customerTotalCount;
            private set => SetProperty(ref _customerTotalCount, value);
        }

        public int CustomerTotalPages => CustomerPageSize <= 0 ? 1 : System.Math.Max(1, (int)System.Math.Ceiling(CustomerTotalCount / (double)CustomerPageSize));

        public ICommand CustomerFirstPageCommand { get; }
        public ICommand CustomerPrevPageCommand { get; }
        public ICommand CustomerNextPageCommand { get; }
        public ICommand CustomerLastPageCommand { get; }

        public Product SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                SetProperty(ref _selectedProduct, value);
                // RelayCommand会自动检测CanExecute，但我们需要确保属性变化被正确通知
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            }
        }

        public Customer SelectedCustomer
        {
            get => _selectedCustomer;
            set => SetProperty(ref _selectedCustomer, value);
        }

        // 产品命令
        public ICommand AddProductCommand { get; }
        public ICommand EditProductCommand { get; }
        public ICommand DeleteProductCommand { get; }

        // 客户命令
        public ICommand AddCustomerCommand { get; }
        public ICommand EditCustomerCommand { get; }
        public ICommand DeleteCustomerCommand { get; }

        public ProductViewModel()
        {
            _productRepository = new ProductRepository();
            _customerRepository = new CustomerRepository();
            Products = new ObservableCollection<Product>();
            Customers = new ObservableCollection<Customer>();

            AddProductCommand = new RelayCommand(AddProduct);
            EditProductCommand = new RelayCommand(EditProduct);
            DeleteProductCommand = new RelayCommand(DeleteProduct);

            AddCustomerCommand = new RelayCommand(AddCustomer);
            EditCustomerCommand = new RelayCommand(EditCustomer);
            DeleteCustomerCommand = new RelayCommand(DeleteCustomer);

            ProductFirstPageCommand = new RelayCommand(() => ProductCurrentPage = 1);
            ProductPrevPageCommand = new RelayCommand(() => ProductCurrentPage = System.Math.Max(1, ProductCurrentPage - 1));
            ProductNextPageCommand = new RelayCommand(() => ProductCurrentPage = System.Math.Min(ProductTotalPages, ProductCurrentPage + 1));
            ProductLastPageCommand = new RelayCommand(() => ProductCurrentPage = ProductTotalPages);

            CustomerFirstPageCommand = new RelayCommand(() => CustomerCurrentPage = 1);
            CustomerPrevPageCommand = new RelayCommand(() => CustomerCurrentPage = System.Math.Max(1, CustomerCurrentPage - 1));
            CustomerNextPageCommand = new RelayCommand(() => CustomerCurrentPage = System.Math.Min(CustomerTotalPages, CustomerCurrentPage + 1));
            CustomerLastPageCommand = new RelayCommand(() => CustomerCurrentPage = CustomerTotalPages);

            LoadProducts();
            LoadCustomers();
        }

        private void AddProduct()
        {
            var dialog = new ProductDialogWindow();
            if (dialog.ShowDialog() == true && dialog.Product != null)
            {
                _productRepository.Add(dialog.Product);
                ProductCurrentPage = 1;
                LoadProducts();
            }
        }

        private void EditProduct()
        {
            if (SelectedProduct == null) return;
            var dialog = new ProductDialogWindow(SelectedProduct);
            if (dialog.ShowDialog() == true && dialog.Product != null)
            {
                _productRepository.Update(dialog.Product);
                LoadProducts();
            }
        }

        private void DeleteProduct()
        {
            if (SelectedProduct != null && 
                MessageBox.Show("确定要删除此产品吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _productRepository.Delete(SelectedProduct.Id);
                ProductCurrentPage = 1;
                LoadProducts();
            }
        }

        private void AddCustomer()
        {
            var dialog = new CustomerDialogWindow();
            if (dialog.ShowDialog() == true && dialog.Customer != null)
            {
                _customerRepository.Add(dialog.Customer);
                CustomerCurrentPage = 1;
                LoadCustomers();
            }
        }

        private void EditCustomer()
        {
            if (SelectedCustomer == null) return;
            var customer = new Customer
            {
                Id = SelectedCustomer.Id,
                OrderNumber = SelectedCustomer.OrderNumber,
                CustomerName = SelectedCustomer.CustomerName,
                Origin = SelectedCustomer.Origin,
                Company = SelectedCustomer.Company
            };
            var dialog = new CustomerDialogWindow(customer);
            if (dialog.ShowDialog() == true && dialog.Customer != null)
            {
                dialog.Customer.Id = SelectedCustomer.Id;
                _customerRepository.Update(dialog.Customer);
                LoadCustomers();
            }
        }

        private void DeleteCustomer()
        {
            if (SelectedCustomer != null && 
                MessageBox.Show("确定要删除此客户吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _customerRepository.Delete(SelectedCustomer.Id);
                CustomerCurrentPage = 1;
                LoadCustomers();
            }
        }

        private void LoadProducts()
        {
            Products.Clear();
            ProductTotalCount = _productRepository.GetCount();
            OnPropertyChanged(nameof(ProductTotalPages));

            int totalPages = ProductTotalPages;
            if (_productCurrentPage > totalPages)
            {
                _productCurrentPage = totalPages;
                OnPropertyChanged(nameof(ProductCurrentPage));
            }

            foreach (var product in _productRepository.GetPaged(_productCurrentPage, ProductPageSize))
            {
                Products.Add(product);
            }
        }

        private void LoadCustomers()
        {
            Customers.Clear();
            CustomerTotalCount = _customerRepository.GetCount();
            OnPropertyChanged(nameof(CustomerTotalPages));

            int totalPages = CustomerTotalPages;
            if (_customerCurrentPage > totalPages)
            {
                _customerCurrentPage = totalPages;
                OnPropertyChanged(nameof(CustomerCurrentPage));
            }

            foreach (var customer in _customerRepository.GetPaged(_customerCurrentPage, CustomerPageSize))
            {
                Customers.Add(customer);
            }
        }
    }
}

