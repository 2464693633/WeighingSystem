using System;

namespace WeighingSystem.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string ProductNumber { get; set; } // 产品编号
        public string ProductName { get; set; } // 产品名称
        public double WeightMin { get; set; } // 重量范围最小值
        public double WeightMax { get; set; } // 重量范围最大值
        public string PersonInCharge { get; set; } // 负责人
        public DateTime CreateTime { get; set; }
        public bool IsSelected { get; set; } // 用于复选框
        
        
        [Obsolete]
        public double ProductWeight { get; set; }
        [Obsolete]
        public string Batch { get; set; }
        public string CustomerName { get; set; }
        public string Remarks { get; set; }
    }
}


