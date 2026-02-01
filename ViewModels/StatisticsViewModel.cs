using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveCharts;
using LiveCharts.Wpf;
using WeighingSystem.Models;
using WeighingSystem.Repositories;
using WeighingSystem.Services;
using WeighingSystem.Views;

namespace WeighingSystem.ViewModels
{
    public class StatisticsViewModel : ObservableObject
    {
        private readonly SmallScaleRepository _smallScaleRepository;
        private readonly LargeScaleRepository _largeScaleRepository;
        private readonly ProductRepository _productRepository;
        private readonly CustomerRepository _customerRepository;
        private readonly ExcelExportService _excelExportService;

        private DateTime _startDate = DateTime.Now.AddDays(-7);
        private DateTime _endDate = DateTime.Now;
        private string _selectedProductName = "全部";

        private int _totalCount;
        private int _qualifiedCount;
        private int _unqualifiedCount;
        private double _qualifiedRate;

        // 表格分页（统计页的小称记录）
        private int _tableCurrentPage = 1;
        private int _tablePageSize = 20;
        private int _tableTotalCount;

        // 表格分页（统计页的大称记录）
        private int _largeTableCurrentPage = 1;
        private int _largeTablePageSize = 20;
        private int _largeTableTotalCount;

        public DateTime StartDate
        {
            get => _startDate;
            set => SetProperty(ref _startDate, value);
        }

        public DateTime EndDate
        {
            get => _endDate;
            set => SetProperty(ref _endDate, value);
        }

        public string SelectedProductName
        {
            get => _selectedProductName;
            set => SetProperty(ref _selectedProductName, value);
        }

        public ObservableCollection<string> ProductNames { get; set; }

        public ObservableCollection<SmallScaleRecord> SmallScaleRecords { get; }
        public ObservableCollection<LargeScaleRecord> LargeScaleRecords { get; }

        private LargeScaleRecord _selectedLargeScaleRecord;
        public LargeScaleRecord SelectedLargeScaleRecord
        {
            get => _selectedLargeScaleRecord;
            set => SetProperty(ref _selectedLargeScaleRecord, value);
        }


        public SeriesCollection SeriesCollection { get; set; }
        public Func<ChartPoint, string> PieLabelPoint { get; }

        public int TotalCount
        {
            get => _totalCount;
            private set => SetProperty(ref _totalCount, value);
        }

        public int QualifiedCount
        {
            get => _qualifiedCount;
            private set => SetProperty(ref _qualifiedCount, value);
        }

        public int UnqualifiedCount
        {
            get => _unqualifiedCount;
            private set => SetProperty(ref _unqualifiedCount, value);
        }

        public double QualifiedRate
        {
            get => _qualifiedRate;
            private set => SetProperty(ref _qualifiedRate, value);
        }

        public int TableCurrentPage
        {
            get => _tableCurrentPage;
            set
            {
                if (SetProperty(ref _tableCurrentPage, value))
                {
                    Query();
                }
            }
        }

        public int TablePageSize
        {
            get => _tablePageSize;
            set
            {
                if (SetProperty(ref _tablePageSize, value))
                {
                    TableCurrentPage = 1;
                    Query();
                }
            }
        }

        public int TableTotalCount
        {
            get => _tableTotalCount;
            private set => SetProperty(ref _tableTotalCount, value);
        }

        public int TableTotalPages => TablePageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TableTotalCount / (double)TablePageSize));

        public ICommand TableFirstPageCommand { get; }
        public ICommand TablePrevPageCommand { get; }
        public ICommand TableNextPageCommand { get; }
        public ICommand TableLastPageCommand { get; }

        public int LargeTableCurrentPage
        {
            get => _largeTableCurrentPage;
            set
            {
                if (SetProperty(ref _largeTableCurrentPage, value))
                {
                    Query();
                }
            }
        }

        public int LargeTablePageSize
        {
            get => _largeTablePageSize;
            set
            {
                if (SetProperty(ref _largeTablePageSize, value))
                {
                    LargeTableCurrentPage = 1;
                    Query();
                }
            }
        }

        public int LargeTableTotalCount
        {
            get => _largeTableTotalCount;
            private set => SetProperty(ref _largeTableTotalCount, value);
        }

        public int LargeTableTotalPages => LargeTablePageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(LargeTableTotalCount / (double)LargeTablePageSize));

        public ICommand LargeTableFirstPageCommand { get; }
        public ICommand LargeTablePrevPageCommand { get; }
        public ICommand LargeTableNextPageCommand { get; }
        public ICommand LargeTableLastPageCommand { get; }

        public ICommand LargePrintPreviewCommand { get; }

        public ICommand QueryCommand { get; }
        
        // 批量删除命令
        public ICommand BatchDeleteSmallScaleCommand { get; }
        public ICommand BatchDeleteLargeScaleCommand { get; }
        
        // 全选命令
        public ICommand SelectAllSmallScaleCommand { get; }
        public ICommand SelectAllLargeScaleCommand { get; }
        
        // 导出Excel命令
        public ICommand ExportSmallScaleToExcelCommand { get; }
        public ICommand ExportLargeScaleToExcelCommand { get; }

        public StatisticsViewModel()
        {
            _smallScaleRepository = new SmallScaleRepository();
            _largeScaleRepository = new LargeScaleRepository();
            _productRepository = new ProductRepository();
            _customerRepository = new CustomerRepository();
            _excelExportService = new ExcelExportService();

            ProductNames = new ObservableCollection<string>();
            SmallScaleRecords = new ObservableCollection<SmallScaleRecord>();
            LargeScaleRecords = new ObservableCollection<LargeScaleRecord>();
            SeriesCollection = new SeriesCollection();

            QueryCommand = new RelayCommand(() =>
            {
                // 用户点击查询时，默认回到第一页
                _tableCurrentPage = 1;
                _largeTableCurrentPage = 1;
                OnPropertyChanged(nameof(TableCurrentPage));
                OnPropertyChanged(nameof(LargeTableCurrentPage));
                Query();
            });
            TableFirstPageCommand = new RelayCommand(() => TableCurrentPage = 1);
            TablePrevPageCommand = new RelayCommand(() => TableCurrentPage = Math.Max(1, TableCurrentPage - 1));
            TableNextPageCommand = new RelayCommand(() => TableCurrentPage = Math.Min(TableTotalPages, TableCurrentPage + 1));
            TableLastPageCommand = new RelayCommand(() => TableCurrentPage = TableTotalPages);

            LargeTableFirstPageCommand = new RelayCommand(() => LargeTableCurrentPage = 1);
            LargeTablePrevPageCommand = new RelayCommand(() => LargeTableCurrentPage = Math.Max(1, LargeTableCurrentPage - 1));
            LargeTableNextPageCommand = new RelayCommand(() => LargeTableCurrentPage = Math.Min(LargeTableTotalPages, LargeTableCurrentPage + 1));
            LargeTableLastPageCommand = new RelayCommand(() => LargeTableCurrentPage = LargeTableTotalPages);

            LargePrintPreviewCommand = new RelayCommand(OpenLargePrintPreview);
            
            BatchDeleteSmallScaleCommand = new RelayCommand(BatchDeleteSmallScale);
            BatchDeleteLargeScaleCommand = new RelayCommand(BatchDeleteLargeScale);
            
            SelectAllSmallScaleCommand = new RelayCommand(SelectAllSmallScale);
            SelectAllLargeScaleCommand = new RelayCommand(SelectAllLargeScale);
            
            ExportSmallScaleToExcelCommand = new RelayCommand(ExportSmallScaleToExcel);
            ExportLargeScaleToExcelCommand = new RelayCommand(ExportLargeScaleToExcel);

            PieLabelPoint = point => $"{point.SeriesView.Title}: {point.Y:N0} ({point.Participation:P0})";

            LoadProductNames();
            Query();
        }

        private void OpenLargePrintPreview()
        {
            if (SelectedLargeScaleRecord == null)
            {
                MessageBox.Show("请先选择一条大称记录。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 优先使用“记录中保存的字段”，确保后续打印不依赖当前页面是否还填写了详细信息
            var product = _productRepository.GetById(SelectedLargeScaleRecord.ProductId) ?? new Product
            {
                Id = SelectedLargeScaleRecord.ProductId,
                ProductName = SelectedLargeScaleRecord.ProductName ?? ""
            };

            var customer = new Customer
            {
                CustomerName = SelectedLargeScaleRecord.CustomerName ?? "",
                OrderNumber = SelectedLargeScaleRecord.OrderNumber ?? "",
                Company = SelectedLargeScaleRecord.Company ?? ""
            };

            var previewWindow = new PrintPreviewWindow(
                SelectedLargeScaleRecord,
                product,
                customer,
                SelectedLargeScaleRecord.OrderNumber,
                boxNumber: SelectedLargeScaleRecord.BoxNumber,
                totalBoxes: SelectedLargeScaleRecord.TotalBoxes,
                weighDate: SelectedLargeScaleRecord.LabelDate ?? SelectedLargeScaleRecord.WeighTime,
                remarks: SelectedLargeScaleRecord.Remarks,
                company: SelectedLargeScaleRecord.Company,
                printerName: null);

            previewWindow.ShowDialog();
        }

        private void LoadProductNames()
        {
            var products = _productRepository.GetAll();
            ProductNames.Clear();

            ProductNames.Add("全部");

            foreach (var product in products)
            {
                if (!string.IsNullOrEmpty(product.ProductName) && !ProductNames.Contains(product.ProductName))
                {
                    ProductNames.Add(product.ProductName);
                }
            }
        }

        private void Query()
        {
            string productFilter = string.IsNullOrWhiteSpace(SelectedProductName) || SelectedProductName == "全部"
                ? null
                : SelectedProductName;

            // 统计：基于筛选条件的全量统计（不随分页变化）
            var stats = _smallScaleRepository.GetQualityStats(StartDate, EndDate, productFilter);
            TotalCount = stats.total;
            QualifiedCount = stats.qualified;
            UnqualifiedCount = stats.unqualified;
            QualifiedRate = TotalCount == 0 ? 0 : (double)QualifiedCount / TotalCount;

            // 表格：分页加载
            TableTotalCount = _smallScaleRepository.GetCount(StartDate, EndDate, productFilter, null);
            OnPropertyChanged(nameof(TableTotalPages));

            int totalPages = TableTotalPages;
            if (_tableCurrentPage > totalPages)
            {
                _tableCurrentPage = totalPages;
                OnPropertyChanged(nameof(TableCurrentPage));
            }

            var pageRecords = _smallScaleRepository.GetRecordsPaged(StartDate, EndDate, productFilter, null, _tableCurrentPage, TablePageSize);

            SmallScaleRecords.Clear();
            foreach (var r in pageRecords)
            {
                r.IsSelected = false; // 重置选中状态
                SmallScaleRecords.Add(r);
            }

            // 大称记录：分页加载（用于后续查询/打印记录追溯）
            LargeTableTotalCount = _largeScaleRepository.GetCount(StartDate, EndDate, productFilter, null);
            OnPropertyChanged(nameof(LargeTableTotalPages));

            int largeTotalPages = LargeTableTotalPages;
            if (_largeTableCurrentPage > largeTotalPages)
            {
                _largeTableCurrentPage = largeTotalPages;
                OnPropertyChanged(nameof(LargeTableCurrentPage));
            }

            var largePageRecords = _largeScaleRepository.GetRecordsPaged(StartDate, EndDate, productFilter, null, _largeTableCurrentPage, LargeTablePageSize);

            LargeScaleRecords.Clear();
            foreach (var r in largePageRecords)
            {
                r.IsSelected = false; // 重置选中状态
                LargeScaleRecords.Add(r);
            }

            SeriesCollection.Clear();
            SeriesCollection.Add(new PieSeries
            {
                Title = "良品",
                Values = new ChartValues<int> { QualifiedCount },
                DataLabels = true,
                LabelPoint = PieLabelPoint,
                Fill = System.Windows.Media.Brushes.SeaGreen
            });
            SeriesCollection.Add(new PieSeries
            {
                Title = "不良品",
                Values = new ChartValues<int> { UnqualifiedCount },
                DataLabels = true,
                LabelPoint = PieLabelPoint,
                Fill = System.Windows.Media.Brushes.IndianRed
            });
        }

        // 全选小称记录
        private void SelectAllSmallScale()
        {
            bool hasUnselected = SmallScaleRecords.Any(r => !r.IsSelected);
            
            // 如果有未选中的记录，则全选；如果全部已选中，则取消全选
            foreach (var record in SmallScaleRecords)
            {
                record.IsSelected = hasUnselected;
            }
        }

        // 全选大称记录
        private void SelectAllLargeScale()
        {
            bool hasUnselected = LargeScaleRecords.Any(r => !r.IsSelected);
            
            // 如果有未选中的记录，则全选；如果全部已选中，则取消全选
            foreach (var record in LargeScaleRecords)
            {
                record.IsSelected = hasUnselected;
            }
        }

        // 导出小称记录到Excel
        private void ExportSmallScaleToExcel()
        {
            try
            {
                // 获取当前筛选条件下的所有记录（不分页）
                string productFilter = string.IsNullOrWhiteSpace(SelectedProductName) || SelectedProductName == "全部"
                    ? null
                    : SelectedProductName;
                
                var allRecords = _smallScaleRepository.GetRecords(StartDate, EndDate, productFilter, null);
                
                if (allRecords.Count == 0)
                {
                    MessageBox.Show("没有符合条件的记录可以导出！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                
                string filePath = _excelExportService.ExportSmallScaleRecords(allRecords, StartDate, EndDate, SelectedProductName);
                
                var result = MessageBox.Show(
                    $"导出成功！\n文件已保存到桌面：\n{Path.GetFileName(filePath)}\n\n是否打开文件？",
                    "导出成功",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                
                if (result == MessageBoxResult.Yes)
                {
                    System.Diagnostics.Process.Start(filePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 导出大称记录到Excel
        private void ExportLargeScaleToExcel()
        {
            try
            {
                // 获取当前筛选条件下的所有记录（不分页）
                string productFilter = string.IsNullOrWhiteSpace(SelectedProductName) || SelectedProductName == "全部"
                    ? null
                    : SelectedProductName;
                
                var allRecords = _largeScaleRepository.GetRecords(StartDate, EndDate, productFilter, null);
                
                if (allRecords.Count == 0)
                {
                    MessageBox.Show("没有符合条件的记录可以导出！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                
                string filePath = _excelExportService.ExportLargeScaleRecords(allRecords, StartDate, EndDate, SelectedProductName);
                
                var result = MessageBox.Show(
                    $"导出成功！\n文件已保存到桌面：\n{Path.GetFileName(filePath)}\n\n是否打开文件？",
                    "导出成功",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                
                if (result == MessageBoxResult.Yes)
                {
                    System.Diagnostics.Process.Start(filePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 批量删除小称记录
        private void BatchDeleteSmallScale()
        {
            // 从SmallScaleRecords中收集所有选中的记录
            var selectedRecords = SmallScaleRecords.Where(r => r.IsSelected).ToList();
            
            // 调试信息：检查是否有选中的记录
            System.Diagnostics.Debug.WriteLine($"小称记录总数: {SmallScaleRecords.Count}, 选中数: {selectedRecords.Count}");
            foreach (var record in SmallScaleRecords)
            {
                System.Diagnostics.Debug.WriteLine($"记录ID: {record.Id}, IsSelected: {record.IsSelected}");
            }
            
            if (selectedRecords.Count == 0)
            {
                MessageBox.Show("请先选择要删除的记录！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"确定要删除选中的 {selectedRecords.Count} 条小称记录吗？\n此操作不可恢复！",
                "确认删除",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    int deletedCount = 0;
                    foreach (var record in selectedRecords)
                    {
                        _smallScaleRepository.Delete(record.Id);
                        deletedCount++;
                    }

                    MessageBox.Show($"成功删除 {deletedCount} 条记录！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // 重新查询以刷新数据
                    Query();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"删除失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // 批量删除大称记录
        private void BatchDeleteLargeScale()
        {
            // 从LargeScaleRecords中收集所有选中的记录
            var selectedRecords = LargeScaleRecords.Where(r => r.IsSelected).ToList();
            
            // 调试信息：检查是否有选中的记录
            System.Diagnostics.Debug.WriteLine($"大称记录总数: {LargeScaleRecords.Count}, 选中数: {selectedRecords.Count}");
            foreach (var record in LargeScaleRecords)
            {
                System.Diagnostics.Debug.WriteLine($"记录ID: {record.Id}, IsSelected: {record.IsSelected}");
            }
            
            if (selectedRecords.Count == 0)
            {
                MessageBox.Show("请先选择要删除的记录！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"确定要删除选中的 {selectedRecords.Count} 条大称记录吗？\n此操作不可恢复！",
                "确认删除",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    int deletedCount = 0;
                    foreach (var record in selectedRecords)
                    {
                        _largeScaleRepository.Delete(record.Id);
                        deletedCount++;
                    }

                    MessageBox.Show($"成功删除 {deletedCount} 条记录！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // 重新查询以刷新数据
                    Query();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"删除失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}

