using System;

namespace WeighingSystem.Models
{
    public class LargeScaleRecord
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public double TotalWeight { get; set; }
        public double? CorrectedWeight { get; set; }
        public bool IsQualified { get; set; }
        public DateTime WeighTime { get; set; }
        public DateTime? CorrectedTime { get; set; }
        public string OriginalWeight { get; set; } // 记录原始重量字符串
        public int Quantity { get; set; } // 装箱数量
        public string CaseNo { get; set; } // 箱号

        // 打印相关（确认记录时一并保存，便于后续直接打印/预览）
        public string OrderNumber { get; set; } // 注文No / 订单号
        public string CustomerName { get; set; } // 得意先
        public string Company { get; set; } // 公司
        public string BoxNumber { get; set; } // 第几箱
        public string TotalBoxes { get; set; } // 总箱数
        public string Remarks { get; set; } // 备注
        public DateTime? LabelDate { get; set; } // 标签日期（界面选择的日期）
        public string PersonInCharge { get; set; } // 负责人
    }
}

