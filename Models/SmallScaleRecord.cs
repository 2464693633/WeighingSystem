using System;
using System.ComponentModel;

namespace WeighingSystem.Models
{
    public class SmallScaleRecord : INotifyPropertyChanged
    {
        private bool _isSelected;

        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public double Weight { get; set; }
        public double? CorrectedWeight { get; set; }
        public bool IsQualified { get; set; }
        public DateTime WeighTime { get; set; }
        public DateTime? CorrectedTime { get; set; }
        public string OriginalWeight { get; set; } // 记录原始重量字符串，用于显示
        
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

