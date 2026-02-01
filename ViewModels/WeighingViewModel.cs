using System;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeighingSystem.Models;
using WeighingSystem.Repositories;
using WeighingSystem.Services;
using WeighingSystem.Views;

namespace WeighingSystem.ViewModels
{
    public class WeighingViewModel : ObservableObject
    {
        private readonly ProductRepository _productRepository;
        private readonly CustomerRepository _customerRepository;
        private readonly SmallScaleRepository _smallScaleRepository;
        private readonly LargeScaleRepository _largeScaleRepository;
        private readonly PrintService _printService;
        private readonly SettingsRepository _settingsRepository;

        // 基本信息
        private Customer _selectedCustomer;
        private Product _selectedProduct;
        private int _boxNumberCounter = 1; // 第几箱计数器（自动计数）
        private string _boxNumber; // 第几箱（显示值）
        private string _totalBoxes; // 总箱数
        private int _quantity; // 数量
        private int _baseCaseNo = 0; // 基础箱号（用户输入的原始值）
        private double _boxWeightMin = 0; // 纸箱重量范围最小值（单位：Kg）
        private double _boxWeightMax = 0; // 纸箱重量范围最大值（单位：Kg）
        private DateTime _weighDate = DateTime.Now;
        private string _remarks;
        private string _orderNumber; // 订单号
        private string _personInCharge; // 负责人

        // 小称相关
        private double _smallCurrentWeight;
        private bool _smallConnected;
        private SmallScaleRecord _selectedSmallRecord;
        private int _smallCurrentPage = 1;
        private int _smallPageSize = 20;
        private int _smallTotalCount;
        private bool _isRefreshingData;

        // 大称相关
        private double _largeCurrentWeight;
        private bool _largeConnected;
        private LargeScaleRecord _selectedLargeRecord;
        private int _largeCurrentPage = 1;
        private int _largePageSize = 20;
        private int _largeTotalCount;
        
        // 打印机相关
        private bool _printerConnected;
        private string _printerName;
        private string _printerError;
        private string _printStatusMessage;

        public ObservableCollection<Customer> Customers { get; set; }
        public ObservableCollection<Product> Products { get; set; }
        public ObservableCollection<SmallScaleRecord> SmallScaleRecords { get; set; }
        public ObservableCollection<LargeScaleRecord> LargeScaleRecords { get; set; }

        // 基本信息属性
        public Customer SelectedCustomer
        {
            get => _selectedCustomer;
            set => SetProperty(ref _selectedCustomer, value);
        }

        public Product SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                if (SetProperty(ref _selectedProduct, value))
                {
                    if (_isRefreshingData) return;

                    // 切换产品时，重置第几箱计数器为1
                    _boxNumberCounter = 1;
                    BoxNumber = "1";
                    OnPropertyChanged(nameof(BoxNumber));
                    // 箱号会自动根据基础箱号和当前第几箱重新计算
                    OnPropertyChanged(nameof(CaseNo));

                    // 小称记录：只显示当前选中产品的最近记录；切换产品重置分页并清空刷新
                    SmallCurrentPage = 1;
                    SelectedSmallRecord = null;
                    LoadSmallRecords();
                }
            }
        }

        public string BoxNumber
        {
            get
            {
                // 如果当前值为空或无效，返回计数器值
                if (string.IsNullOrWhiteSpace(_boxNumber))
                {
                    return _boxNumberCounter.ToString();
                }
                return _boxNumber;
            }
            set
            {
                // 当用户手动输入时，更新计数器和显示值
                if (int.TryParse(value, out int parsedValue) && parsedValue > 0)
                {
                    _boxNumberCounter = parsedValue;
                    SetProperty(ref _boxNumber, value);
                }
                else if (string.IsNullOrWhiteSpace(value))
                {
                    // 如果输入为空，使用计数器值
                    SetProperty(ref _boxNumber, _boxNumberCounter.ToString());
                }
                // 无效输入时，不更新属性，保持原值
            }
        }

        public string TotalBoxes
        {
            get => _totalBoxes;
            set => SetProperty(ref _totalBoxes, value);
        }

        public int Quantity
        {
            get => _quantity;
            set => SetProperty(ref _quantity, value);
        }

        public string CaseNo
        {
            get
            {
                // 自动计算：基础箱号 + 当前第几箱，格式化为四位数
                int calculatedCaseNo = _baseCaseNo + _boxNumberCounter;
                return calculatedCaseNo.ToString("D4"); // D4表示四位数，不足前面补0
            }
            set
            {
                // 当用户手动输入箱号时，尝试解析出基础箱号
                if (int.TryParse(value, out int inputCaseNo))
                {
                    // 从输入的箱号中减去当前第几箱，得到基础箱号
                    int newBaseCaseNo = inputCaseNo - _boxNumberCounter;
                    // 确保基础箱号不为负数
                    if (newBaseCaseNo < 0)
                    {
                        newBaseCaseNo = 0;
                    }
                    // 更新基础箱号
                    if (_baseCaseNo != newBaseCaseNo)
                    {
                        _baseCaseNo = newBaseCaseNo;
                        OnPropertyChanged(nameof(CaseNo));
                    }
                }
                else if (string.IsNullOrWhiteSpace(value))
                {
                    // 如果输入为空，重置基础箱号为0
                    if (_baseCaseNo != 0)
                    {
                        _baseCaseNo = 0;
                        OnPropertyChanged(nameof(CaseNo));
                    }
                }
                // 无效输入时，不更新，但需要触发属性通知以恢复显示值
                else
                {
                    OnPropertyChanged(nameof(CaseNo));
                }
            }
        }

        public DateTime WeighDate
        {
            get => _weighDate;
            set => SetProperty(ref _weighDate, value);
        }

        public string Remarks
        {
            get => _remarks;
            set => SetProperty(ref _remarks, value);
        }

        public string OrderNumber
        {
            get => _orderNumber;
            set => SetProperty(ref _orderNumber, value);
        }

        public string PersonInCharge
        {
            get => _personInCharge;
            set => SetProperty(ref _personInCharge, value);
        }

        // 纸箱重量范围属性
        public double BoxWeightMin
        {
            get => _boxWeightMin;
            set
            {
                if (SetProperty(ref _boxWeightMin, value))
                {
                    // 保存到设置中
                    _settingsRepository?.SetBoxWeightMin(value);
                }
            }
        }

        public double BoxWeightMax
        {
            get => _boxWeightMax;
            set
            {
                if (SetProperty(ref _boxWeightMax, value))
                {
                    // 保存到设置中
                    _settingsRepository?.SetBoxWeightMax(value);
                }
            }
        }

        // 小称属性

        public double SmallCurrentWeight
        {
            get => _smallCurrentWeight;
            set => SetProperty(ref _smallCurrentWeight, value);
        }

        public bool SmallConnected
        {
            get => _smallConnected;
            set => SetProperty(ref _smallConnected, value);
        }

        public SmallScaleRecord SelectedSmallRecord
        {
            get => _selectedSmallRecord;
            set => SetProperty(ref _selectedSmallRecord, value);
        }

        // 小称分页属性
        public int SmallCurrentPage
        {
            get => _smallCurrentPage;
            set
            {
                if (SetProperty(ref _smallCurrentPage, value))
                {
                    LoadSmallRecords();
                }
            }
        }

        public int SmallPageSize
        {
            get => _smallPageSize;
            set
            {
                if (SetProperty(ref _smallPageSize, value))
                {
                    SmallCurrentPage = 1;
                    LoadSmallRecords();
                }
            }
        }

        public int SmallTotalCount
        {
            get => _smallTotalCount;
            private set => SetProperty(ref _smallTotalCount, value);
        }

        public int SmallTotalPages => SmallPageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(SmallTotalCount / (double)SmallPageSize));

        // 大称属性

        public double LargeCurrentWeight
        {
            get => _largeCurrentWeight;
            set => SetProperty(ref _largeCurrentWeight, value);
        }

        public bool LargeConnected
        {
            get => _largeConnected;
            set => SetProperty(ref _largeConnected, value);
        }


        public LargeScaleRecord SelectedLargeRecord
        {
            get => _selectedLargeRecord;
            set => SetProperty(ref _selectedLargeRecord, value);
        }

        // 大称分页属性
        public int LargeCurrentPage
        {
            get => _largeCurrentPage;
            set
            {
                if (SetProperty(ref _largeCurrentPage, value))
                {
                    LoadLargeRecords();
                }
            }
        }

        public int LargePageSize
        {
            get => _largePageSize;
            set
            {
                if (SetProperty(ref _largePageSize, value))
                {
                    LargeCurrentPage = 1;
                    LoadLargeRecords();
                }
            }
        }

        public int LargeTotalCount
        {
            get => _largeTotalCount;
            private set => SetProperty(ref _largeTotalCount, value);
        }

        public int LargeTotalPages => LargePageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(LargeTotalCount / (double)LargePageSize));

        // 打印机属性
        public bool PrinterConnected
        {
            get => _printerConnected;
            set => SetProperty(ref _printerConnected, value);
        }

        public string PrinterName
        {
            get => _printerName;
            set => SetProperty(ref _printerName, value);
        }

        public string PrinterError
        {
            get => _printerError;
            set => SetProperty(ref _printerError, value);
        }

        public string PrintStatusMessage
        {
            get => _printStatusMessage;
            set => SetProperty(ref _printStatusMessage, value);
        }

        // 小称命令
        public ICommand SmallDeleteCommand { get; }
        public ICommand SmallFirstPageCommand { get; }
        public ICommand SmallPrevPageCommand { get; }
        public ICommand SmallNextPageCommand { get; }
        public ICommand SmallLastPageCommand { get; }

        // 大称命令
        public ICommand LargeConfirmWeightCommand { get; }
        public ICommand LargeDeleteCommand { get; }
        public ICommand LargeFirstPageCommand { get; }
        public ICommand LargePrevPageCommand { get; }
        public ICommand LargeNextPageCommand { get; }
        public ICommand LargeLastPageCommand { get; }
        
        // 第几箱调整命令
        public ICommand IncrementBoxNumberCommand { get; }
        public ICommand DecrementBoxNumberCommand { get; }

        public WeighingViewModel()
        {
            _productRepository = new ProductRepository();
            _customerRepository = new CustomerRepository();
            _smallScaleRepository = new SmallScaleRepository();
            _largeScaleRepository = new LargeScaleRepository();
            _printService = new PrintService();
            _settingsRepository = new SettingsRepository();

            Customers = new ObservableCollection<Customer>();
            Products = new ObservableCollection<Product>();
            SmallScaleRecords = new ObservableCollection<SmallScaleRecord>();
            LargeScaleRecords = new ObservableCollection<LargeScaleRecord>();

            WeighDate = DateTime.Now;
            BoxNumber = "1"; // 初始化第几箱为1
            _baseCaseNo = 0; // 初始化基础箱号为0（箱号会自动计算为0001）
            
            // 从设置中加载纸箱重量范围
            LoadBoxWeightSettings();

            SmallDeleteCommand = new RelayCommand(SmallDelete);
            SmallFirstPageCommand = new RelayCommand(() => SmallCurrentPage = 1);
            SmallPrevPageCommand = new RelayCommand(() => SmallCurrentPage = Math.Max(1, SmallCurrentPage - 1));
            SmallNextPageCommand = new RelayCommand(() => SmallCurrentPage = Math.Min(SmallTotalPages, SmallCurrentPage + 1));
            SmallLastPageCommand = new RelayCommand(() => SmallCurrentPage = SmallTotalPages);

            LargeConfirmWeightCommand = new RelayCommand(LargeConfirmWeight);
            LargeDeleteCommand = new RelayCommand(LargeDelete);
            LargeFirstPageCommand = new RelayCommand(() => LargeCurrentPage = 1);
            LargePrevPageCommand = new RelayCommand(() => LargeCurrentPage = Math.Max(1, LargeCurrentPage - 1));
            LargeNextPageCommand = new RelayCommand(() => LargeCurrentPage = Math.Min(LargeTotalPages, LargeCurrentPage + 1));
            LargeLastPageCommand = new RelayCommand(() => LargeCurrentPage = LargeTotalPages);
            
            // 第几箱调整命令
            IncrementBoxNumberCommand = new RelayCommand(IncrementBoxNumber);
            DecrementBoxNumberCommand = new RelayCommand(DecrementBoxNumber);

            LoadCustomers();
            LoadProducts();
            LoadSmallRecords();
            LoadLargeRecords();
            
            // 加载打印机设置并检查状态
            LoadPrinterSettings();
            CheckPrinterStatus();
            
            // 启动定时器定期检查打印机状态（每5秒检查一次）
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(5);
            timer.Tick += (s, e) => CheckPrinterStatus();
            timer.Start();
        }
        
        private void LoadBoxWeightSettings()
        {
            try
            {
                BoxWeightMin = _settingsRepository.GetBoxWeightMin();
                BoxWeightMax = _settingsRepository.GetBoxWeightMax();
            }
            catch
            {
                BoxWeightMin = 0;
                BoxWeightMax = 0;
            }
        }
        
        private void LoadPrinterSettings()
        {
            // 从设置中加载打印机名称
            try
            {
                string savedPrinterName = _settingsRepository.GetPrinterName();
                if (!string.IsNullOrEmpty(savedPrinterName))
                {
                    PrinterName = savedPrinterName;
                }
                else
                {
                    // 如果没有保存的设置，尝试使用默认打印机
                    if (System.Drawing.Printing.PrinterSettings.InstalledPrinters.Count > 0)
                    {
                        var printerSettings = new System.Drawing.Printing.PrinterSettings();
                        PrinterName = printerSettings.PrinterName;
                        // 保存默认打印机到设置
                        _settingsRepository.SetPrinterName(PrinterName);
                    }
                    else
                    {
                        PrinterName = "未设置";
                    }
                }
            }
            catch
            {
                PrinterName = "未设置";
            }
        }
        
        private void CheckPrinterStatus()
        {
            // 每次检查时重新加载打印机设置（以便及时反映系统设置页面的更改）
            string savedPrinterName = _settingsRepository.GetPrinterName();
            if (!string.IsNullOrEmpty(savedPrinterName) && savedPrinterName != PrinterName)
            {
                PrinterName = savedPrinterName;
            }
            
            if (string.IsNullOrEmpty(PrinterName) || PrinterName == "未设置")
            {
                PrinterConnected = false;
                PrinterError = "未选择打印机";
                return;
            }
            
            try
            {
                // 重要：不要在状态轮询里调用打印机OpenPort。
                // 避免在状态检查时频繁打开/关闭打印机端口，影响使用体验。
                // 这里改为用 Windows 打印系统判断“是否安装/名称是否有效”。
                var ps = new System.Drawing.Printing.PrinterSettings { PrinterName = PrinterName };
                if (!ps.IsValid)
                {
                    PrinterConnected = false;
                    PrinterError = $"未找到打印机：{PrinterName}。请在“系统参数”重新选择，或检查“设备和打印机”中的名称是否一致。";
                    return;
                }

                PrinterConnected = true;
                PrinterError = null;
            }
            catch (Exception ex)
            {
                PrinterConnected = false;
                PrinterError = $"连接异常: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"打印机连接异常: {PrinterName}, 异常信息: {ex.Message}");
            }
        }
        
        private string GetPrinterErrorMessage(int errorCode)
        {
            switch (errorCode)
            {
                case 1:
                    return "打印机未连接或未开机，或驱动未正确安装";
                case 2:
                    return "打印机端口已被占用";
                case 3:
                    return "打印机通信错误";
                default:
                    return $"连接失败，错误代码: {errorCode}";
            }
        }

        public void RefreshData()
        {
            _isRefreshingData = true;
            // 保存当前选中的客户和产品ID（用于刷新后恢复）
            int? savedCustomerId = SelectedCustomer?.Id;
            int? savedProductId = SelectedProduct?.Id;
            
            // 保存其他基础信息字段
            string savedBoxNumber = BoxNumber;
            string savedTotalBoxes = TotalBoxes;
            int savedQuantity = Quantity;
            int savedBaseCaseNo = _baseCaseNo; // 保存基础箱号（而不是计算后的箱号）
            DateTime savedWeighDate = WeighDate;
            string savedRemarks = Remarks;
            
            // 刷新数据
            LoadCustomers();
            LoadProducts();

            // 恢复选中的客户
            if (savedCustomerId.HasValue)
            {
                SelectedCustomer = Customers.FirstOrDefault(c => c.Id == savedCustomerId.Value);
            }
            
            // 恢复选中的产品
            if (savedProductId.HasValue)
            {
                SelectedProduct = Products.FirstOrDefault(p => p.Id == savedProductId.Value);
            }
            
            // 恢复其他基础信息字段
            BoxNumber = savedBoxNumber;
            TotalBoxes = savedTotalBoxes;
            Quantity = savedQuantity;
            _baseCaseNo = savedBaseCaseNo; // 恢复基础箱号（箱号会自动重新计算）
            OnPropertyChanged(nameof(CaseNo));
            WeighDate = savedWeighDate;
            Remarks = savedRemarks;

            // 记录刷新：放在恢复 SelectedProduct 之后（小称表格需要按产品过滤）
            _isRefreshingData = false;
            LoadSmallRecords();
            LoadLargeRecords();
        }

        private void LoadCustomers()
        {
            Customers.Clear();
            foreach (var customer in _customerRepository.GetAll())
            {
                Customers.Add(customer);
            }
        }

        private void LoadProducts()
        {
            Products.Clear();
            foreach (var product in _productRepository.GetAll())
            {
                Products.Add(product);
            }
        }

        // 处理小称串口数据（由SystemSettingsViewModel调用）
        public void HandleSmallScaleData(string data)
        {
            var weight = WeightParser.ParseWeight(data);
            if (weight.HasValue)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    SmallCurrentWeight = weight.Value;
                    AutoRecordSmallWeight(weight.Value);
                });
            }
        }

        // 自动记录小称重量（每次接收到数据都记录）
        private void AutoRecordSmallWeight(double weight)
        {
            // 检查产品是否已选择
            if (SelectedProduct == null)
            {
                return; // 没有选择产品，不自动记录
            }

            // 从产品信息中读取重量范围
            double minWeight = SelectedProduct.WeightMin;
            double maxWeight = SelectedProduct.WeightMax;

            // 判断是否合格
            bool isQualified = weight >= minWeight && weight <= maxWeight;
            
            // 创建记录
            var record = new SmallScaleRecord
            {
                ProductId = SelectedProduct.Id,
                ProductName = SelectedProduct.ProductName,
                Weight = weight,
                IsQualified = isQualified,
                WeighTime = DateTime.Now
            };

            try
            {
                // 保存到数据库
                _smallScaleRepository.Add(record);
                
                LoadSmallRecords();
            }
            catch
            {
                // 不显示错误消息，避免干扰用户操作
            }
        }

        // 处理大称串口数据（由SystemSettingsViewModel调用）
        // 大称发送的数据格式：三位小数的值，单位是KG
        public void HandleLargeScaleData(string data)
        {
            var weight = WeightParser.ParseWeight(data);
            if (weight.HasValue)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    LargeCurrentWeight = weight.Value;
                });
            }
        }

        // 更新连接状态（由SystemSettingsViewModel调用）
        public void UpdateSmallConnected(bool connected)
        {
            SmallConnected = connected;
        }

        public void UpdateLargeConnected(bool connected)
        {
            LargeConnected = connected;
        }


        private void SmallDelete()
        {
            if (SelectedSmallRecord == null) return;
            
            if (System.Windows.MessageBox.Show("确定要删除这条记录吗？", "确认", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes)
            {
                try
                {
                    _smallScaleRepository.Delete(SelectedSmallRecord.Id);
                    LoadSmallRecords();
                    System.Windows.MessageBox.Show("删除成功！", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"删除失败: {ex.Message}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
        }


        // 确认并直接打印（不保存记录）
        private void LargeConfirmWeight()
        {
            if (SelectedProduct == null)
            {
                System.Windows.MessageBox.Show("请选择产品！", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            if (Quantity <= 0)
            {
                System.Windows.MessageBox.Show("请输入数量！", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            // 从产品信息中读取重量范围
            double minWeight = SelectedProduct.WeightMin;
            double maxWeight = SelectedProduct.WeightMax;

            // 检查重量范围是否有效
            if (maxWeight <= minWeight || maxWeight <= 0)
            {
                System.Windows.MessageBox.Show($"产品未设置重量范围！\n当前范围: {minWeight} - {maxWeight}", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            // 计算总重量的范围：产品重量范围 * 数量 + 纸箱重量范围
            // 产品重量范围单位是克(g)，大称数据单位是Kg，需要转换
            double minWeightKg = minWeight / 1000.0;
            double maxWeightKg = maxWeight / 1000.0;
            double minProductWeight = minWeightKg * Quantity;
            double maxProductWeight = maxWeightKg * Quantity;
            
            // 加上纸箱重量范围
            double minTotalWeight = minProductWeight + BoxWeightMin;
            double maxTotalWeight = maxProductWeight + BoxWeightMax;

            // 判断总重量是否在范围内
            bool isQualified = LargeCurrentWeight >= minTotalWeight && LargeCurrentWeight <= maxTotalWeight;

            // 如果不合格，弹出确认对话框
            if (!isQualified)
            {
                var dialog = new Views.WeightWarningDialog(LargeCurrentWeight, minTotalWeight, maxTotalWeight);
                dialog.ShowDialog();
                
                if (dialog.DialogResult != true)
                {
                    return; // 用户选择不打印，直接返回
                }
            }

            // 创建记录对象
            var record = new LargeScaleRecord
            {
                ProductId = SelectedProduct.Id,
                ProductName = SelectedProduct.ProductName,
                TotalWeight = LargeCurrentWeight, // 存储为Kg，界面显示Kg
                IsQualified = isQualified,
                WeighTime = DateTime.Now,
                OriginalWeight = LargeCurrentWeight.ToString("F3"), // 三位小数，Kg单位
                Quantity = Quantity,
                CaseNo = CaseNo,

                // 从当前页面获取所有字段
                OrderNumber = OrderNumber ?? "",
                CustomerName = SelectedCustomer?.CustomerName ?? "",
                Company = SelectedCustomer?.Company ?? "",
                BoxNumber = BoxNumber ?? "",
                TotalBoxes = TotalBoxes ?? "",
                Remarks = Remarks ?? "",
                LabelDate = WeighDate,
                PersonInCharge = PersonInCharge ?? ""
            };

            // 先保存记录到数据库
            try
            {
                _largeScaleRepository.Add(record);
                LoadLargeRecords();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"保存记录失败: {ex.Message}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return; // 保存失败，不执行打印
            }

            // 然后执行打印
            try
            {
                _printService.PrintLabel(
                    record,
                    SelectedProduct,
                    SelectedCustomer,
                    OrderNumber,
                    BoxNumber,
                    TotalBoxes,
                    WeighDate,
                    Remarks,
                    SelectedCustomer?.Company,
                    PrinterName
                );
                
                // 显示成功提示，3秒后自动消失
                PrintStatusMessage = "✓ 记录已保存，打印成功！";
                
                var timer = new System.Windows.Threading.DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(3);
                timer.Tick += (s, args) =>
                {
                    timer.Stop();
                    PrintStatusMessage = "";
                };
                timer.Start();
                
                // 打印成功后清空当前重量，并自动增加第几箱计数器
                LargeCurrentWeight = 0;
                _boxNumberCounter++;
                BoxNumber = _boxNumberCounter.ToString();
                // 箱号会自动根据基础箱号和当前第几箱重新计算
                OnPropertyChanged(nameof(CaseNo));
            }
            catch (Exception ex)
            {
                // 打印失败时显示错误提示，5秒后自动消失
                PrintStatusMessage = $"✗ 打印失败: {ex.Message}（记录已保存）";
                
                var errorTimer = new System.Windows.Threading.DispatcherTimer();
                errorTimer.Interval = TimeSpan.FromSeconds(5);
                errorTimer.Tick += (s, args) =>
                {
                    errorTimer.Stop();
                    PrintStatusMessage = "";
                };
                errorTimer.Start();
            }
        }

        private void LargeDelete()
        {
            if (SelectedLargeRecord == null) return;
            
            if (System.Windows.MessageBox.Show("确定要删除这条记录吗？", "确认", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes)
            {
                try
                {
                    _largeScaleRepository.Delete(SelectedLargeRecord.Id);
                    LoadLargeRecords();
                    System.Windows.MessageBox.Show("删除成功！", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"删除失败: {ex.Message}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
        }


        private void LoadSmallRecords()
        {
            SmallScaleRecords.Clear();

            if (SelectedProduct == null)
            {
                SmallTotalCount = 0;
                if (_smallCurrentPage != 1)
                {
                    _smallCurrentPage = 1;
                    OnPropertyChanged(nameof(SmallCurrentPage));
                }
                OnPropertyChanged(nameof(SmallTotalPages));
                return;
            }

            SmallTotalCount = _smallScaleRepository.GetCountByProductId(SelectedProduct.Id);
            OnPropertyChanged(nameof(SmallTotalPages));

            int totalPages = SmallTotalPages;
            if (_smallCurrentPage > totalPages)
            {
                _smallCurrentPage = totalPages;
                OnPropertyChanged(nameof(SmallCurrentPage));
            }

            var pageRecords = _smallScaleRepository.GetRecordsByProductIdPaged(SelectedProduct.Id, _smallCurrentPage, SmallPageSize);
            foreach (var record in pageRecords)
            {
                SmallScaleRecords.Add(record);
            }
        }

        private void LoadLargeRecords()
        {
            LargeScaleRecords.Clear();

            LargeTotalCount = _largeScaleRepository.GetCount(null, null, null, null);
            OnPropertyChanged(nameof(LargeTotalPages));

            int totalPages = LargeTotalPages;
            if (_largeCurrentPage > totalPages)
            {
                _largeCurrentPage = totalPages;
                OnPropertyChanged(nameof(LargeCurrentPage));
            }

            var pageRecords = _largeScaleRepository.GetRecordsPaged(null, null, null, null, _largeCurrentPage, LargePageSize);
            foreach (var record in pageRecords)
            {
                LargeScaleRecords.Add(record);
            }
        }
        
        // 增加第几箱
        private void IncrementBoxNumber()
        {
            _boxNumberCounter++;
            BoxNumber = _boxNumberCounter.ToString();
            // 箱号会自动根据基础箱号和当前第几箱重新计算
            OnPropertyChanged(nameof(CaseNo));
        }
        
        // 减少第几箱（最小为1）
        private void DecrementBoxNumber()
        {
            if (_boxNumberCounter > 1)
            {
                _boxNumberCounter--;
                BoxNumber = _boxNumberCounter.ToString();
                // 箱号会自动根据基础箱号和当前第几箱重新计算
                OnPropertyChanged(nameof(CaseNo));
            }
        }
    }
}

