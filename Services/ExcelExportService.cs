using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using WeighingSystem.Models;

namespace WeighingSystem.Services
{
    public class ExcelExportService
    {
        public string ExportSmallScaleRecords(List<SmallScaleRecord> records, DateTime? startDate, DateTime? endDate, string productName)
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("小称记录");
                
                // 设置标题
                worksheet.Cell(1, 1).Value = "称重管理系统 - 小称记录导出";
                worksheet.Cell(1, 1).Style.Font.Bold = true;
                worksheet.Cell(1, 1).Style.Font.FontSize = 16;
                worksheet.Range(1, 1, 1, 5).Merge();
                
                // 设置导出信息
                int currentRow = 3;
                worksheet.Cell(currentRow, 1).Value = $"导出时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                currentRow++;
                
                if (startDate.HasValue || endDate.HasValue)
                {
                    string dateRange = "";
                    if (startDate.HasValue && endDate.HasValue)
                        dateRange = $"{startDate.Value:yyyy-MM-dd} 至 {endDate.Value:yyyy-MM-dd}";
                    else if (startDate.HasValue)
                        dateRange = $"{startDate.Value:yyyy-MM-dd} 起";
                    else if (endDate.HasValue)
                        dateRange = $"至 {endDate.Value:yyyy-MM-dd}";
                    
                    worksheet.Cell(currentRow, 1).Value = $"查询日期：{dateRange}";
                    currentRow++;
                }
                
                if (!string.IsNullOrEmpty(productName) && productName != "全部")
                {
                    worksheet.Cell(currentRow, 1).Value = $"产品筛选：{productName}";
                    currentRow++;
                }
                
                // 计算统计数据
                int totalCount = records.Count;
                int qualifiedCount = records.Count(r => r.IsQualified);
                int unqualifiedCount = records.Count(r => !r.IsQualified);
                double qualifiedRate = totalCount == 0 ? 0 : (double)qualifiedCount / totalCount;
                
                // 添加统计信息
                worksheet.Cell(currentRow, 1).Value = $"记录总数：{totalCount} 条";
                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"良品数量：{qualifiedCount} 条";
                worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Green;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"不良品数量：{unqualifiedCount} 条";
                worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Red;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"合格率：{qualifiedRate:P2}";
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                if (qualifiedRate >= 0.95)
                {
                    worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Green;
                }
                else if (qualifiedRate >= 0.8)
                {
                    worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Orange;
                }
                else
                {
                    worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Red;
                }
                currentRow += 2;
                
                // 设置表头
                var headers = new[] { "序号", "称重时间", "产品名称", "重量(g)", "合格状态" };
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(currentRow, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }
                currentRow++;
                
                // 填充数据
                for (int i = 0; i < records.Count; i++)
                {
                    var record = records[i];
                    worksheet.Cell(currentRow, 1).Value = i + 1;
                    worksheet.Cell(currentRow, 2).Value = record.WeighTime.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cell(currentRow, 3).Value = record.ProductName ?? "";
                    worksheet.Cell(currentRow, 4).Value = record.Weight;
                    worksheet.Cell(currentRow, 5).Value = record.IsQualified ? "合格" : "不合格";
                    
                    // 设置合格状态的颜色
                    var statusCell = worksheet.Cell(currentRow, 5);
                    if (record.IsQualified)
                    {
                        statusCell.Style.Font.FontColor = XLColor.Green;
                    }
                    else
                    {
                        statusCell.Style.Font.FontColor = XLColor.Red;
                    }
                    statusCell.Style.Font.Bold = true;
                    
                    // 设置边框
                    for (int col = 1; col <= headers.Length; col++)
                    {
                        worksheet.Cell(currentRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    
                    currentRow++;
                }
                
                // 自动调整列宽
                worksheet.ColumnsUsed().AdjustToContents();
                
                // 生成文件名
                string fileName = $"小称记录_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);
                
                // 保存文件
                workbook.SaveAs(filePath);
                return filePath;
            }
        }
        
        public string ExportLargeScaleRecords(List<LargeScaleRecord> records, DateTime? startDate, DateTime? endDate, string productName)
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("大称记录");
                
                // 设置标题
                worksheet.Cell(1, 1).Value = "称重管理系统 - 大称记录导出";
                worksheet.Cell(1, 1).Style.Font.Bold = true;
                worksheet.Cell(1, 1).Style.Font.FontSize = 16;
                worksheet.Range(1, 1, 1, 12).Merge();
                
                // 设置导出信息
                int currentRow = 3;
                worksheet.Cell(currentRow, 1).Value = $"导出时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                currentRow++;
                
                if (startDate.HasValue || endDate.HasValue)
                {
                    string dateRange = "";
                    if (startDate.HasValue && endDate.HasValue)
                        dateRange = $"{startDate.Value:yyyy-MM-dd} 至 {endDate.Value:yyyy-MM-dd}";
                    else if (startDate.HasValue)
                        dateRange = $"{startDate.Value:yyyy-MM-dd} 起";
                    else if (endDate.HasValue)
                        dateRange = $"至 {endDate.Value:yyyy-MM-dd}";
                    
                    worksheet.Cell(currentRow, 1).Value = $"查询日期：{dateRange}";
                    currentRow++;
                }
                
                if (!string.IsNullOrEmpty(productName) && productName != "全部")
                {
                    worksheet.Cell(currentRow, 1).Value = $"产品筛选：{productName}";
                    currentRow++;
                }
                
                // 计算统计数据
                int totalCount = records.Count;
                int qualifiedCount = records.Count(r => r.IsQualified);
                int unqualifiedCount = records.Count(r => !r.IsQualified);
                double qualifiedRate = totalCount == 0 ? 0 : (double)qualifiedCount / totalCount;
                
                // 添加统计信息
                worksheet.Cell(currentRow, 1).Value = $"记录总数：{totalCount} 条";
                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"良品数量：{qualifiedCount} 条";
                worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Green;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"不良品数量：{unqualifiedCount} 条";
                worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Red;
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                currentRow++;
                worksheet.Cell(currentRow, 1).Value = $"合格率：{qualifiedRate:P2}";
                worksheet.Cell(currentRow, 1).Style.Font.Bold = true;
                if (qualifiedRate >= 0.95)
                {
                    worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Green;
                }
                else if (qualifiedRate >= 0.8)
                {
                    worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Orange;
                }
                else
                {
                    worksheet.Cell(currentRow, 1).Style.Font.FontColor = XLColor.Red;
                }
                currentRow += 2;
                
                // 设置表头
                var headers = new[] { 
                    "序号", "称重时间", "产品名称", "总重量(kg)", "数量", "箱号", 
                    "合格状态", "客户名称", "订单号", "负责人", "标签日期", "备注" 
                };
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(currentRow, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }
                currentRow++;
                
                // 填充数据
                for (int i = 0; i < records.Count; i++)
                {
                    var record = records[i];
                    worksheet.Cell(currentRow, 1).Value = i + 1;
                    worksheet.Cell(currentRow, 2).Value = record.WeighTime.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cell(currentRow, 3).Value = record.ProductName ?? "";
                    worksheet.Cell(currentRow, 4).Value = record.TotalWeight;
                    worksheet.Cell(currentRow, 5).Value = record.Quantity;
                    worksheet.Cell(currentRow, 6).Value = record.CaseNo ?? "";
                    worksheet.Cell(currentRow, 7).Value = record.IsQualified ? "合格" : "不合格";
                    worksheet.Cell(currentRow, 8).Value = record.CustomerName ?? "";
                    worksheet.Cell(currentRow, 9).Value = record.OrderNumber ?? "";
                    worksheet.Cell(currentRow, 10).Value = record.PersonInCharge ?? "";
                    worksheet.Cell(currentRow, 11).Value = record.LabelDate?.ToString("yyyy-MM-dd") ?? "";
                    worksheet.Cell(currentRow, 12).Value = record.Remarks ?? "";
                    
                    // 设置合格状态的颜色
                    var statusCell = worksheet.Cell(currentRow, 7);
                    if (record.IsQualified)
                    {
                        statusCell.Style.Font.FontColor = XLColor.Green;
                    }
                    else
                    {
                        statusCell.Style.Font.FontColor = XLColor.Red;
                    }
                    statusCell.Style.Font.Bold = true;
                    
                    // 设置边框
                    for (int col = 1; col <= headers.Length; col++)
                    {
                        worksheet.Cell(currentRow, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }
                    
                    currentRow++;
                }
                
                // 自动调整列宽
                worksheet.ColumnsUsed().AdjustToContents();
                
                // 生成文件名
                string fileName = $"大称记录_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);
                
                // 保存文件
                workbook.SaveAs(filePath);
                return filePath;
            }
        }
    }
}