using System;

namespace WeighingSystem.Models
{
    public class SmallScaleRecord
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public double Weight { get; set; }
        public double? CorrectedWeight { get; set; }
        public bool IsQualified { get; set; }
        public DateTime WeighTime { get; set; }
        public DateTime? CorrectedTime { get; set; }
        public string OriginalWeight { get; set; } // 记录原始重量字符串，用于显示
    }
}

