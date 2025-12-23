using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Text;
using System.IO;
using System.Windows;
using WeighingSystem.Models;
using ZXing;
using ZXing.QrCode;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WeighingSystem.Services
{
    public class LabelColumnConfig
    {
        [Obsolete("请使用 MarginTop, MarginBottom, MarginLeft, MarginRight 分别设置")]
        public float Margin { get; set; } = 10f;
        
        public float MarginTop { get; set; } = 6f;
        public float MarginBottom { get; set; } = 6f;
        public float MarginLeft { get; set; } = 6f;
        public float MarginRight { get; set; } = 6f;
        public float LineHeight { get; set; } = 43f;
        public float TableWidthReduction { get; set; } = 0f;
        
        public float LabelColumnWidth { get; set; } = 190f;
        public float LeftValueColumnWidth { get; set; } = 200f;
        
        public float RightLabelColumnRatio { get; set; } = 0.35f;
        public float QrCellRatio { get; set; } = 0.40f;
        public float RightValueColumnRatio => 1.0f - RightLabelColumnRatio - QrCellRatio;
        
        public float MinRightValueWidth { get; set; } = 150f;
        public float MinQrCellWidth { get; set; } = 120f;
        public float MinRightLabelWidth { get; set; } = 100f;
        
        public float NormalFontSize { get; set; } = 4f;
        public float SmallFontSize { get; set; } = 4f;
    }

    public class PrintService
    {
        private static readonly LabelColumnConfig _columnConfig = new LabelColumnConfig
        {
            MarginTop = 16f,
            MarginBottom = 6f,
            MarginLeft = 2f,
            MarginRight = 10f,
#pragma warning disable CS0618
            Margin = 6f,
#pragma warning restore CS0618
            
            LineHeight = 43f,
            TableWidthReduction = 430f,
            
            LabelColumnWidth = 210f,
            LeftValueColumnWidth = 160f,
            
            RightLabelColumnRatio = 0.55f,
            QrCellRatio = 0.40f,
            
            MinRightValueWidth = 100f,
            MinQrCellWidth = 170f,
            MinRightLabelWidth = 185f,
            
            NormalFontSize = 3.5f,
            SmallFontSize = 3.5f
        };
        
        private LargeScaleRecord _record;
        private Product _product;
        private Customer _customer;
        private string _orderNumber;
        private string _boxNumber;
        private string _totalBoxes;
        private DateTime _weighDate;
        private string _remarks;
        private string _company;
        private string _printerName;

        public PrintService()
        {
            _printerName = null;
        }

        private static string SanitizeTsplText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\"", "'").Replace("\r", " ").Replace("\n", " ");
        }

        private static string SanitizeZplText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\r", " ").Replace("\n", " ");
        }

        private static bool ContainsJapanese(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text)
            {
                if ((c >= 0x3040 && c <= 0x309F) ||
                    (c >= 0x30A0 && c <= 0x30FF) ||
                    (c >= 0x4E00 && c <= 0x9FAF))
                {
                    return true;
                }
            }
            return false;
        }

        private static FontFamily GetJapaneseFontFamily()
        {
            string[] fontNames = { "MS Gothic", "MS PGothic", "Yu Gothic", "Meiryo", "SimSun", "Microsoft YaHei" };
            
            foreach (string fontName in fontNames)
            {
                try
                {
                    FontFamily family = new FontFamily(fontName);
                    if (family.IsStyleAvailable(System.Drawing.FontStyle.Regular))
                    {
                        return family;
                    }
                }
                catch
                {
                }
            }
            
            return System.Drawing.SystemFonts.DefaultFont.FontFamily;
        }


        private static string TruncateTsplText(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = SanitizeTsplText(s);
            if (s.Length <= maxLen) return s;
            return s.Substring(0, Math.Max(0, maxLen - 3)) + "...";
        }

        private static string SanitizeQrValue(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";

            s = s.Replace("|", " ")
                 .Replace(";", " ")
                 .Replace("=", ":")
                 .Replace("\r", " ")
                 .Replace("\n", " ")
                 .Replace("\t", " ")
                 .Replace("\"", "'");

            while (s.Contains("  "))
            {
                s = s.Replace("  ", " ");
            }

            return s.Trim();
        }

        private static string TruncateQrValue(string s, int maxLen)
        {
            s = SanitizeQrValue(s);
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length <= maxLen) return s;
            return s.Substring(0, Math.Max(0, maxLen - 3)) + "...";
        }

        private string BuildQrData(string productNumber, string packageInfo, double weightKg)
        {
            string pn = TruncateQrValue(productNumber ?? "", 24);
            string name = TruncateQrValue(_product?.ProductName ?? "", 60);
            string qty = TruncateQrValue(_record?.Quantity.ToString() ?? "0", 10);
            string pkg = TruncateQrValue(packageInfo ?? "", 15);
            string dt = _weighDate.ToString("yyyy/MM/dd");
            string w = $"{weightKg:F2}kg";
            string caseNo = TruncateQrValue(_record?.CaseNo ?? "", 24);
            string inCharge = TruncateQrValue(_product?.PersonInCharge ?? "", 30);
            string orderNo = TruncateQrValue(_orderNumber ?? "", 24);
            string customer = TruncateQrValue(_customer?.CustomerName ?? "", 60);
            string country = "MADE IN CHINA";
            string company = TruncateQrValue(_company ?? _customer?.Company ?? "", 80);
            string note = TruncateQrValue(_remarks ?? "", 140);

            var valuesFixed = new List<string>
            {
                pn,
                name,
                qty,
                pkg,
                dt,
                w,
                caseNo,
                inCharge,
                orderNo,
                customer,
                country,
                company,
                note
            };

            string result = string.Join(";", valuesFixed);

            const int maxTotalLen = 320;
            if (result.Length > maxTotalLen)
            {
                int overflow = result.Length - maxTotalLen;
                int newNoteLen = Math.Max(10, note.Length - overflow - 5);
                note = TruncateQrValue(_remarks ?? "", newNoteLen);
                valuesFixed[12] = note;
                result = string.Join(";", valuesFixed);
            }

            if (result.Length > maxTotalLen)
            {
                valuesFixed[11] = TruncateQrValue(_company ?? _customer?.Company ?? "", 40);
                valuesFixed[1] = TruncateQrValue(_product?.ProductName ?? "", 40);
                valuesFixed[9] = TruncateQrValue(_customer?.CustomerName ?? "", 40);
                result = string.Join(";", valuesFixed);
            }

            if (result.Length > maxTotalLen)
            {
                result = result.Substring(0, maxTotalLen);
            }

            var valuesFinal = new List<string>();
            foreach (var v in valuesFixed)
            {
                if (!string.IsNullOrWhiteSpace(v))
                {
                    valuesFinal.Add(v);
                }
            }
            if (valuesFinal.Count == 0) return "";

            return string.Join(";", valuesFinal);
        }

        public void SetPrinterName(string printerName)
        {
            _printerName = printerName;
        }

        public void PrintLabel(LargeScaleRecord record, Product product, Customer customer = null, 
            string orderNumber = null, string boxNumber = null, string totalBoxes = null, 
            DateTime? weighDate = null, string remarks = null, string company = null, string printerName = null)
        {
            _record = record;
            _product = product;
            _customer = customer;
            _orderNumber = orderNumber ?? "";
            _boxNumber = boxNumber ?? "";
            _totalBoxes = totalBoxes ?? "";
            _weighDate = weighDate ?? DateTime.Now;
            _remarks = remarks ?? "";
            _company = company ?? "";
            
            string targetPrinter = printerName ?? _printerName;
            
            if (!string.IsNullOrEmpty(targetPrinter))
            {
                PrintWithGraphics(targetPrinter);
            }
            else
            {
                string defaultPrinter = GetDefaultPrinter();
                if (!string.IsNullOrEmpty(defaultPrinter))
                {
                    PrintWithGraphics(defaultPrinter);
                }
                else
                {
                    throw new Exception("未指定打印机名称。请先设置打印机名称或端口（如 USB001, COM1 或 Windows 打印机名称）。");
                }
            }
        }



        private string GetDefaultPrinter()
        {
            try
            {
                var settingsRepo = new Repositories.SettingsRepository();
                if (System.Drawing.Printing.PrinterSettings.InstalledPrinters.Count > 0)
                {
                    var printerSettings = new System.Drawing.Printing.PrinterSettings();
                    return printerSettings.PrinterName;
                }
            }
            catch
            {
            }
            return null;
        }

        private void PrintWithGraphics(string printerName)
        {
            try
            {
                PrintDocument printDoc = new PrintDocument();
                
                if (!string.IsNullOrEmpty(printerName))
                {
                    printDoc.PrinterSettings.PrinterName = printerName;
                }
                
                PaperSize customSize = new PaperSize("Custom Label", 
                    (int)(100 * 100 / 25.4),
                    (int)(60 * 100 / 25.4));
                customSize.RawKind = (int)PaperKind.Custom;
                
                printDoc.DefaultPageSettings.PaperSize = customSize;
                printDoc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
                printDoc.DefaultPageSettings.Landscape = false;
                
                printDoc.PrintPage += (sender, e) =>
                {
                    try
                    {
                        float printerDpiX = e.Graphics.DpiX;
                        float printerDpiY = e.Graphics.DpiY;
                        float bitmapDpi = Math.Max(printerDpiX, 600f);
                        
                        int bitmapWidth = (int)(100 * bitmapDpi / 25.4);
                        int bitmapHeight = (int)(60 * bitmapDpi / 25.4);
                        
                        float labelWidthPixels = 100f * printerDpiX / 25.4f;
                        float labelHeightPixels = 60f * printerDpiY / 25.4f;
                        
                        using (Bitmap labelBitmap = new Bitmap(bitmapWidth, bitmapHeight))
                        {
                            labelBitmap.SetResolution(bitmapDpi, bitmapDpi);
                            
                            using (Graphics bitmapGraphics = Graphics.FromImage(labelBitmap))
                            {
                                bitmapGraphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                                bitmapGraphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                                bitmapGraphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                bitmapGraphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                                bitmapGraphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                                
                                bitmapGraphics.Clear(Color.White);
                                DrawLabelContent(bitmapGraphics);
                            }
                            
                            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                            e.Graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                            
                            RectangleF destRect = new RectangleF(0, 0, labelWidthPixels, labelHeightPixels);
                            e.Graphics.DrawImage(labelBitmap, destRect);
                        }
                        
                        e.HasMorePages = false;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"打印页面绘制失败: {ex.Message}");
                        e.Cancel = true;
                    }
                };
                
                printDoc.Print();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"图形打印失败: {ex.Message}");
                MessageBox.Show($"打印失败: {ex.Message}", "打印错误", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }


        public Bitmap GeneratePreviewImage(LargeScaleRecord record, Product product, Customer customer = null,
            string orderNumber = null, string boxNumber = null, string totalBoxes = null,
            DateTime? weighDate = null, string remarks = null, string company = null)
        {
            _record = record;
            _product = product;
            _customer = customer;
            _orderNumber = orderNumber ?? "";
            _boxNumber = boxNumber ?? "";
            _totalBoxes = totalBoxes ?? "";
            _weighDate = weighDate ?? DateTime.Now;
            _remarks = remarks ?? "";
            _company = company ?? "";

            int width = 1181;
            int height = 709;
            Bitmap bitmap = new Bitmap(width, height);
            bitmap.SetResolution(300f, 300f);
            Graphics g = Graphics.FromImage(bitmap);
            
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);

            DrawLabelContent(g);

            g.Dispose();
            return bitmap;
        }

        public string SavePreviewImage(LargeScaleRecord record, Product product, Customer customer = null,
            string orderNumber = null, string boxNumber = null, string totalBoxes = null,
            DateTime? weighDate = null, string remarks = null, string company = null, string filePath = null)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                string fileName = $"Label_{record?.Id}_{DateTime.Now:yyyyMMddHHmmss}.png";
                filePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), fileName);
            }

            using (Bitmap bitmap = GeneratePreviewImage(record, product, customer, orderNumber, boxNumber, totalBoxes, weighDate, remarks, company))
            {
                bitmap.Save(filePath, System.Drawing.Imaging.ImageFormat.Png);
            }

            return filePath;
        }

        private void DrawLabelContent(Graphics g)
        {
            FontFamily fontFamily = GetJapaneseFontFamily();
            LabelColumnConfig config = _columnConfig;
            
            float dpiScale = g.DpiX / 96f;
            float normalFontSize = config.NormalFontSize * dpiScale;
            float smallFontSize = config.SmallFontSize * dpiScale;
            
            Font normalFont = new Font(fontFamily, normalFontSize, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
            Font smallFont = new Font(fontFamily, smallFontSize, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
            Brush brush = Brushes.Black;
            float borderWidth = Math.Max(2f, g.DpiX / 300f);
            Pen borderPen = new Pen(Color.Black, borderWidth);

            float pageWidth = 1181;
            
            float marginTop = config.MarginTop;
            float marginBottom = config.MarginBottom;
            float marginLeft = config.MarginLeft;
            float marginRight = config.MarginRight;
            
#pragma warning disable CS0618
            if (config.Margin > 0 && (config.MarginTop == 6f && config.MarginBottom == 6f && config.MarginLeft == 6f && config.MarginRight == 6f))
            {
                marginTop = marginBottom = marginLeft = marginRight = config.Margin;
            }
#pragma warning restore CS0618
            
            float startY = marginTop;
            float y = startY;
            float lineHeight = config.LineHeight;
            float leftX = marginLeft;
            
            float labelColWidth = config.LabelColumnWidth;
            float leftValueColWidth = config.LeftValueColumnWidth;
            
            float maxTableWidth = pageWidth - marginLeft - marginRight;
            float tableWidth = maxTableWidth - config.TableWidthReduction;
            
            float leftColumnsWidth = labelColWidth + leftValueColWidth;
            float rightAvailableWidth = tableWidth - leftColumnsWidth;
            
            float rightLabelColWidth = rightAvailableWidth * config.RightLabelColumnRatio;
            float rightValueColWidth = rightAvailableWidth * config.RightValueColumnRatio;
            
            float qrCellWidth = (rightLabelColWidth + rightValueColWidth) * config.QrCellRatio;
            
            if (rightValueColWidth < config.MinRightValueWidth)
            {
                float shortage = config.MinRightValueWidth - rightValueColWidth;
                if (rightLabelColWidth - shortage >= config.MinRightLabelWidth)
                {
                    rightLabelColWidth = rightLabelColWidth - shortage;
                    rightValueColWidth = config.MinRightValueWidth;
                }
                else
                {
                    rightLabelColWidth = Math.Max(config.MinRightLabelWidth, rightAvailableWidth * 0.3f);
                    rightValueColWidth = rightAvailableWidth - rightLabelColWidth;
                }
            }
            
            if (qrCellWidth < config.MinQrCellWidth)
            {
                qrCellWidth = Math.Max(config.MinQrCellWidth, rightAvailableWidth * 0.3f);
            }
            
            if (rightValueColWidth <= 0)
            {
                rightValueColWidth = Math.Max(50f, rightAvailableWidth * 0.3f);
                rightLabelColWidth = rightAvailableWidth - rightValueColWidth;
            }
            
            float labelX = leftX;
            float leftValueX = labelX + labelColWidth;
            float middleLineX = leftValueX + leftValueColWidth;
            float rightLabelX = middleLineX;
            float rightValueX = rightLabelX + rightLabelColWidth;
            float rightValueLineX = rightValueX;
            
            float tableHeight = 10 * lineHeight;

            float qrCellX = rightLabelX;
            float qrCellWidthActual = rightLabelColWidth + rightValueColWidth;
            float qrCellTopY = startY + 6 * lineHeight;
            float qrCellHeight = 4 * lineHeight;
            
            if (qrCellWidth < qrCellWidthActual)
            {
                qrCellX = leftX + tableWidth - qrCellWidth;
            }
            else
            {
                qrCellWidth = qrCellWidthActual;
            }
            
            if (qrCellX + qrCellWidth > pageWidth - marginRight)
            {
                qrCellWidth = pageWidth - marginRight - qrCellX;
            }

            float valueMaxRightX = qrCellX - 5;
            float valueRectWidth = Math.Max(10, valueMaxRightX - (leftValueX + 5));
            
            var valueFormat = new StringFormat
            {
                Trimming = StringTrimming.None,
                FormatFlags = StringFormatFlags.NoWrap,
                LineAlignment = StringAlignment.Center
            };
            
            var rightValueFormat = new StringFormat
            {
                Trimming = StringTrimming.None,
                FormatFlags = StringFormatFlags.NoWrap,
                LineAlignment = StringAlignment.Center
            };

            var labelFormat = new StringFormat
            {
                Trimming = StringTrimming.None,
                FormatFlags = StringFormatFlags.NoWrap,
                LineAlignment = StringAlignment.Center
            };

            Font FitFont(Font baseFont, string text, float maxWidth, float maxHeight, float minSize)
            {
                text = text ?? "";
                float size = baseFont.Size;
                Font current = baseFont;

                if (text.Length == 0) return current;

                var fmt = new StringFormat(StringFormat.GenericTypographic)
                {
                    FormatFlags = StringFormatFlags.NoWrap
                };

                while (size > minSize)
                {
                    SizeF measured = g.MeasureString(text, current, new SizeF(maxWidth, maxHeight), fmt);
                    if (measured.Width <= maxWidth + 0.5f && measured.Height <= maxHeight + 0.5f)
                    {
                        return current;
                    }

                    size -= 0.5f;
                    if (!ReferenceEquals(current, baseFont)) current.Dispose();
                    current = new Font(baseFont.FontFamily, size, baseFont.Style, GraphicsUnit.Pixel);
                }

                return current;
            }

            void DrawCellText(string text, RectangleF rect, bool isLabel, bool mayNeedFit, bool isRightValue = false)
            {
                Font baseF = isLabel ? smallFont : normalFont;
                var fmt = isLabel ? labelFormat : (isRightValue ? rightValueFormat : valueFormat);
                Font f = baseF;
                if (mayNeedFit)
                {
                    float currentDpiScale = g.DpiX / 96f;
                    float minLabelSize = 8f * currentDpiScale;
                    float minValueSize = 9f * currentDpiScale;
                    f = FitFont(baseF, text ?? "", rect.Width, rect.Height, isLabel ? minLabelSize : minValueSize);
                }

                g.DrawString(text ?? "", f, brush, rect, fmt);

                if (!ReferenceEquals(f, baseF)) f.Dispose();
            }
            
            g.DrawRectangle(borderPen, leftX, startY, tableWidth, tableHeight);
            g.DrawLine(borderPen, leftValueX, startY, leftValueX, startY + tableHeight);
            
            float row3Y = startY + 2 * lineHeight;
            float row4Y = startY + 3 * lineHeight;
            float row5Y = startY + 4 * lineHeight;
            g.DrawLine(borderPen, middleLineX, row3Y, middleLineX, row3Y + lineHeight);
            g.DrawLine(borderPen, middleLineX, row4Y, middleLineX, row4Y + lineHeight);
            g.DrawLine(borderPen, middleLineX, row5Y, middleLineX, row5Y + lineHeight);
            
            g.DrawLine(borderPen, rightValueLineX, row3Y, rightValueLineX, row3Y + lineHeight);
            g.DrawLine(borderPen, rightValueLineX, row4Y, rightValueLineX, row4Y + lineHeight);
            g.DrawLine(borderPen, rightValueLineX, row5Y, rightValueLineX, row5Y + lineHeight);

            g.DrawLine(borderPen, qrCellX, qrCellTopY, qrCellX, startY + tableHeight);

            float rowY = y;
            DrawCellText("品番 Parts No.", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            string productNumber = _product?.ProductNumber;
            if (string.IsNullOrEmpty(productNumber))
            {
                productNumber = _product?.Id.ToString() ?? "";
            }
            DrawCellText(productNumber, new RectangleF(leftValueX + 5, rowY, tableWidth - (leftValueX - leftX) - 10, lineHeight), false, true);
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, leftX + tableWidth, y);

            rowY = y;
            DrawCellText("品名 Parts Name", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_product?.ProductName ?? "", new RectangleF(leftValueX + 5, rowY, tableWidth - (leftValueX - leftX) - 10, lineHeight), false, true);
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, leftX + tableWidth, y);

            rowY = y;
            DrawCellText("数量 Qty", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_record?.Quantity.ToString() ?? "0", new RectangleF(leftValueX + 5, rowY, leftValueColWidth - 10, lineHeight), false, true);
            DrawCellText("個口 Package", new RectangleF(rightLabelX + 5, rowY, rightLabelColWidth - 10, lineHeight), true, false);
            string packageInfo = "";
            if (!string.IsNullOrEmpty(_boxNumber) && !string.IsNullOrEmpty(_totalBoxes))
            {
                packageInfo = $"{_boxNumber}/{_totalBoxes}";
            }
            else if (!string.IsNullOrEmpty(_boxNumber))
            {
                packageInfo = _boxNumber;
            }
            else
            {
                packageInfo = "1/1";
            }
            if (rightValueColWidth > 10)
            {
                DrawCellText(packageInfo, new RectangleF(rightValueX + 5, rowY, Math.Max(10, rightValueColWidth - 10), lineHeight), false, true, true);
            }
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, leftX + tableWidth, y);

            rowY = y;
            DrawCellText("日付 Date", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_weighDate.ToString("yyyy/MM/dd"), new RectangleF(leftValueX + 5, rowY, leftValueColWidth - 10, lineHeight), false, false);
            DrawCellText("重量 Weight", new RectangleF(rightLabelX + 5, rowY, rightLabelColWidth - 10, lineHeight), true, false);
            double weightKg = _record?.CorrectedWeight ?? _record?.TotalWeight ?? 0;
            if (rightValueColWidth > 10)
            {
                DrawCellText($"{weightKg:F2}kg", new RectangleF(rightValueX + 5, rowY, rightValueColWidth - 10, lineHeight), false, false, true);
            }
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, leftX + tableWidth, y);

            rowY = y;
            DrawCellText("ケースNo Case No.", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_record?.CaseNo ?? "", new RectangleF(leftValueX + 5, rowY, leftValueColWidth - 10, lineHeight), false, true);
            DrawCellText("担当 in Charge", new RectangleF(rightLabelX + 5, rowY, rightLabelColWidth - 10, lineHeight), true, false);
            if (rightValueColWidth > 10)
            {
                string personInCharge = _record?.PersonInCharge ?? _product?.PersonInCharge ?? "";
                DrawCellText(personInCharge, new RectangleF(rightValueX + 5, rowY, rightValueColWidth - 10, lineHeight), false, true, true);
            }
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, leftX + tableWidth, y);

            rowY = y;
            DrawCellText("注文No Order No.", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_orderNumber, new RectangleF(leftValueX + 5, rowY, tableWidth - (leftValueX - leftX) - 10, lineHeight), false, true);
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, leftX + tableWidth, y);

            rowY = y;
            DrawCellText("得意先 Customer", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_customer?.CustomerName ?? "", new RectangleF(leftValueX + 5, rowY, valueRectWidth, lineHeight), false, true);
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, qrCellX, y);

            rowY = y;
            DrawCellText("生産国 Country", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText("MADE IN CHINA", new RectangleF(leftValueX + 5, rowY, valueRectWidth, lineHeight), false, false);
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, qrCellX, y);

            rowY = y;
            DrawCellText("会社 Company", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_company ?? _customer?.Company ?? "", new RectangleF(leftValueX + 5, rowY, valueRectWidth, lineHeight), false, true);
            y += lineHeight;
            g.DrawLine(borderPen, leftX, y, qrCellX, y);

            rowY = y;
            DrawCellText("備考 Note", new RectangleF(labelX + 5, rowY, labelColWidth - 10, lineHeight), true, false);
            DrawCellText(_remarks, new RectangleF(leftValueX + 5, rowY, valueRectWidth, lineHeight), false, true);
            y += lineHeight;

            string qrData = BuildQrData(productNumber, packageInfo, weightKg);

            float qrPadding = 8;
            float qrDrawSize = Math.Min(qrCellWidth - qrPadding * 2, qrCellHeight - qrPadding * 2);
            if (qrDrawSize < 30) qrDrawSize = 30;
            float qrDrawX = qrCellX + (qrCellWidth - qrDrawSize) / 2f;
            float qrDrawY = qrCellTopY + (qrCellHeight - qrDrawSize) / 2f;
            
            if (qrDrawX + qrDrawSize > pageWidth - marginRight)
            {
                qrDrawX = pageWidth - marginRight - qrDrawSize;
            }

            var qrWriter = new BarcodeWriter
            {
                Format = BarcodeFormat.QR_CODE,
                Options = new QrCodeEncodingOptions
                {
                    Height = (int)qrDrawSize,
                    Width = (int)qrDrawSize,
                    Margin = 1,
                    CharacterSet = "UTF-8"
                }
            };

            Bitmap qrBitmap = qrWriter.Write(qrData);
            g.DrawImage(qrBitmap, qrDrawX, qrDrawY, qrDrawSize, qrDrawSize);

            normalFont.Dispose();
            smallFont.Dispose();
            qrBitmap.Dispose();
            borderPen.Dispose();
        }
    }
}

