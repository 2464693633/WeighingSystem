using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeighingSystem.Repositories;
using WeighingSystem.Services;

namespace WeighingSystem.ViewModels
{
    public class SystemSettingsViewModel : ObservableObject
    {
        private SerialPortService _smallScalePort;
        private SerialPortService _largeScalePort;
        private string _smallPortName = "COM1";
        private string _largePortName = "COM2";
        private bool _smallConnected;
        private bool _largeConnected;
        private string _printerName;
        private readonly SettingsRepository _settingsRepository;

        public string[] AvailablePorts => SerialPort.GetPortNames();
        
        public ObservableCollection<string> AvailablePrinters { get; set; }

        public string SmallPortName
        {
            get => _smallPortName;
            set
            {
                if (SetProperty(ref _smallPortName, value))
                {
                    // 保存串口名称
                    if (_settingsRepository != null)
                    {
                        _settingsRepository.SetSmallPortName(value);
                    }
                }
            }
        }

        public string LargePortName
        {
            get => _largePortName;
            set
            {
                if (SetProperty(ref _largePortName, value))
                {
                    // 保存串口名称
                    if (_settingsRepository != null)
                    {
                        _settingsRepository.SetLargePortName(value);
                    }
                }
            }
        }

        public bool SmallConnected
        {
            get => _smallConnected;
            set => SetProperty(ref _smallConnected, value);
        }

        public bool LargeConnected
        {
            get => _largeConnected;
            set => SetProperty(ref _largeConnected, value);
        }

        public string PrinterName
        {
            get => _printerName;
            set
            {
                if (SetProperty(ref _printerName, value))
                {
                    // 保存打印机名称
                    if (_settingsRepository != null)
                    {
                        _settingsRepository.SetPrinterName(value);
                    }
                }
            }
        }

        public ICommand SmallConnectCommand { get; }
        public ICommand SmallDisconnectCommand { get; }
        public ICommand LargeConnectCommand { get; }
        public ICommand LargeDisconnectCommand { get; }

        // 事件：用于通知称重界面串口状态变化
        public event System.EventHandler<string> SmallPortDataReceived;
        public event System.EventHandler<string> LargePortDataReceived;
        public event System.EventHandler<bool> SmallConnectedChanged;
        public event System.EventHandler<bool> LargeConnectedChanged;

        public SystemSettingsViewModel()
        {
            _settingsRepository = new SettingsRepository();
            
            // 加载上次保存的串口设置
            SmallPortName = _settingsRepository.GetSmallPortName();
            LargePortName = _settingsRepository.GetLargePortName();
            
            // 加载打印机列表
            LoadPrinters();
            
            // 加载上次保存的打印机设置
            PrinterName = _settingsRepository.GetPrinterName();
            
            _smallScalePort = new SerialPortService(SmallPortName);
            _largeScalePort = new SerialPortService(LargePortName);

            _smallScalePort.DataReceived += (s, data) => SmallPortDataReceived?.Invoke(this, data);
            _largeScalePort.DataReceived += (s, data) => LargePortDataReceived?.Invoke(this, data);

            SmallConnectCommand = new RelayCommand(SmallConnect);
            SmallDisconnectCommand = new RelayCommand(SmallDisconnect);
            LargeConnectCommand = new RelayCommand(LargeConnect);
            LargeDisconnectCommand = new RelayCommand(LargeDisconnect);
            
            // 自动连接上次设置的串口
            AutoConnectPorts();
        }
        
        private void LoadPrinters()
        {
            AvailablePrinters = new ObservableCollection<string>();
            try
            {
                foreach (string printer in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
                {
                    AvailablePrinters.Add(printer);
                }
                
                // 如果没有打印机，添加一个"未设置"选项
                if (AvailablePrinters.Count == 0)
                {
                    AvailablePrinters.Add("未设置");
                }
            }
            catch
            {
                AvailablePrinters.Add("未设置");
            }
        }
        
        private void AutoConnectPorts()
        {
            // 检查是否需要自动连接
            bool autoConnectSmall = _settingsRepository.GetAutoConnectSmall();
            bool autoConnectLarge = _settingsRepository.GetAutoConnectLarge();
            
            // 如果上次是连接状态，则自动连接
            if (autoConnectSmall && !string.IsNullOrEmpty(SmallPortName))
            {
                System.Threading.Tasks.Task.Delay(500).ContinueWith(_ =>
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        SmallConnect();
                    });
                });
            }
            
            if (autoConnectLarge && !string.IsNullOrEmpty(LargePortName))
            {
                System.Threading.Tasks.Task.Delay(500).ContinueWith(_ =>
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        LargeConnect();
                    });
                });
            }
        }

        private void SmallConnect()
        {
            _smallScalePort.Disconnect();
            _smallScalePort = new SerialPortService(SmallPortName);
            _smallScalePort.DataReceived += (s, data) => SmallPortDataReceived?.Invoke(this, data);
            SmallConnected = _smallScalePort.Connect();
            
            // 保存串口设置和连接状态
            _settingsRepository.SetSmallPortName(SmallPortName);
            _settingsRepository.SetAutoConnectSmall(SmallConnected);
            
            SmallConnectedChanged?.Invoke(this, SmallConnected);
        }

        private void SmallDisconnect()
        {
            _smallScalePort.Disconnect();
            SmallConnected = false;
            
            // 保存断开状态
            _settingsRepository.SetAutoConnectSmall(false);
            
            SmallConnectedChanged?.Invoke(this, SmallConnected);
        }

        private void LargeConnect()
        {
            _largeScalePort.Disconnect();
            _largeScalePort = new SerialPortService(LargePortName);
            _largeScalePort.DataReceived += (s, data) => LargePortDataReceived?.Invoke(this, data);
            LargeConnected = _largeScalePort.Connect();
            
            // 保存串口设置和连接状态
            _settingsRepository.SetLargePortName(LargePortName);
            _settingsRepository.SetAutoConnectLarge(LargeConnected);
            
            LargeConnectedChanged?.Invoke(this, LargeConnected);
        }

        private void LargeDisconnect()
        {
            _largeScalePort.Disconnect();
            LargeConnected = false;
            
            // 保存断开状态
            _settingsRepository.SetAutoConnectLarge(false);
            
            LargeConnectedChanged?.Invoke(this, LargeConnected);
        }
    }
}

