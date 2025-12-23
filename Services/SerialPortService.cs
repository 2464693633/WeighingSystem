using System;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace WeighingSystem.Services
{
    public class SerialPortService : IDisposable
    {
        private SerialPort _serialPort;
        private string _portName;
        private int _baudRate;
        private bool _isConnected;
        private StringBuilder _buffer; // 数据缓冲区，用于累积可能分多次接收的数据

        public event EventHandler<string> DataReceived;
        public bool IsConnected => _isConnected;

        public SerialPortService(string portName, int baudRate = 9600)
        {
            _portName = portName;
            _baudRate = baudRate;
            _buffer = new StringBuilder();
        }

        public bool Connect()
        {
            try
            {
                if (_serialPort != null && _serialPort.IsOpen)
                {
                    _serialPort.Close();
                }

                _serialPort = new SerialPort(_portName, _baudRate, Parity.None, 8, StopBits.One)
                {
                    ReadTimeout = 500,
                    WriteTimeout = 500
                };

                _serialPort.DataReceived += SerialPort_DataReceived;
                _serialPort.Open();
                _isConnected = true;
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"串口连接失败: {ex.Message}");
                _isConnected = false;
                return false;
            }
        }

        public void Disconnect()
        {
            if (_serialPort != null && _serialPort.IsOpen)
            {
                _serialPort.DataReceived -= SerialPort_DataReceived;
                _serialPort.Close();
                _isConnected = false;
            }
        }

        // 将十六进制字符串转换为字节数组
        // 例如: "20 20 32 36" -> [0x20, 0x20, 0x32, 0x36]
        private byte[] HexStringToBytes(string hexString)
        {
            if (string.IsNullOrWhiteSpace(hexString))
                return new byte[0];

            // 移除空格
            hexString = hexString.Replace(" ", "").Replace("-", "");
            
            // 如果长度不是偶数，无法转换
            if (hexString.Length % 2 != 0)
                return new byte[0];

            byte[] bytes = new byte[hexString.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                string hexByte = hexString.Substring(i * 2, 2);
                if (byte.TryParse(hexByte, System.Globalization.NumberStyles.HexNumber, null, out byte b))
                {
                    bytes[i] = b;
                }
                else
                {
                    return new byte[0]; // 解析失败
                }
            }
            return bytes;
        }

        // 检查字符串是否是十六进制字符串格式（包含空格分隔的十六进制数）
        private bool IsHexString(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
                return false;

            // 检查是否包含典型的十六进制模式：两个十六进制字符 + 空格
            // 例如: "20 32 36" 或 "20-32-36"
            return Regex.IsMatch(data, @"^([0-9A-Fa-f]{2}[\s\-]?)+$");
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string data = _serialPort.ReadExisting();
                
                if (!string.IsNullOrEmpty(data))
                {
                    string actualData = data;
                    if (IsHexString(data))
                    {
                        byte[] bytes = HexStringToBytes(data);
                        if (bytes.Length > 0)
                        {
                            actualData = Encoding.ASCII.GetString(bytes);
                        }
                    }
                    
                    _buffer.Append(actualData);
                    string bufferContent = _buffer.ToString();
                    
                    bool hasEsc = bufferContent.Contains("\x1B");
                    bool hasEnter = bufferContent.Contains("ENTER");
                    bool hasCr = bufferContent.Contains("\r");
                    bool hasLf = bufferContent.Contains("\n");
                    
                    if (hasEsc || hasEnter || hasCr || hasLf)
                    {
                        DataReceived?.Invoke(this, bufferContent);
                        _buffer.Clear();
                    }
                    else
                    {
                        if (_buffer.Length > 100)
                        {
                            _buffer.Clear();
                        }
                        else if (_buffer.Length >= 10 && Regex.IsMatch(bufferContent, @"\d+\.\d+"))
                        {
                            DataReceived?.Invoke(this, bufferContent);
                            _buffer.Clear();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取串口数据失败: {ex.Message}");
                _buffer.Clear(); // 出错时清空缓冲区
            }
        }

        public void Dispose()
        {
            Disconnect();
            _serialPort?.Dispose();
        }
    }
}

