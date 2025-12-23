using System;

namespace WeighingSystem.Models
{
    public class Customer
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } // 订单编号
        public string CustomerName { get; set; } // 客户名称
        public string Origin { get; set; } // 产地
        public string Company { get; set; } // 公司
        public DateTime CreateTime { get; set; }
        public bool IsSelected { get; set; } // 用于复选框
    }
}

