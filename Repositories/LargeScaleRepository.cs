using System;
using System.Collections.Generic;
using System.Data.SQLite;
using WeighingSystem.Database;
using WeighingSystem.Models;

namespace WeighingSystem.Repositories
{
    public class LargeScaleRepository
    {
        private LargeScaleRecord MapLargeRecord(SQLiteDataReader reader)
        {
            var record = new LargeScaleRecord();

            for (int i = 0; i < reader.FieldCount; i++)
            {
                string name = reader.GetName(i).ToLower();
                if (reader.IsDBNull(i)) continue;

                switch (name)
                {
                    case "id":
                        record.Id = reader.GetInt32(i);
                        break;
                    case "productid":
                        record.ProductId = reader.GetInt32(i);
                        break;
                    case "productname":
                        record.ProductName = reader.GetString(i);
                        break;
                    case "totalweight":
                        record.TotalWeight = reader.GetDouble(i);
                        break;
                    case "correctedweight":
                        record.CorrectedWeight = reader.GetDouble(i);
                        break;
                    case "isqualified":
                        record.IsQualified = reader.GetInt32(i) == 1;
                        break;
                    case "weightime":
                        record.WeighTime = reader.GetDateTime(i);
                        break;
                    case "correctedtime":
                        record.CorrectedTime = reader.GetDateTime(i);
                        break;
                    case "originalweight":
                        record.OriginalWeight = reader.GetString(i);
                        break;
                    case "quantity":
                        record.Quantity = reader.GetInt32(i);
                        break;
                    case "caseno":
                        record.CaseNo = reader.GetString(i);
                        break;
                    case "ordernumber":
                        record.OrderNumber = reader.GetString(i);
                        break;
                    case "customername":
                        record.CustomerName = reader.GetString(i);
                        break;
                    case "company":
                        record.Company = reader.GetString(i);
                        break;
                    case "boxnumber":
                        record.BoxNumber = reader.GetString(i);
                        break;
                    case "totalboxes":
                        record.TotalBoxes = reader.GetString(i);
                        break;
                    case "remarks":
                        record.Remarks = reader.GetString(i);
                        break;
                    case "labeldate":
                        record.LabelDate = reader.GetDateTime(i);
                        break;
                    case "personincharge":
                        record.PersonInCharge = reader.GetString(i);
                        break;
                }
            }

            // 避免null字符串
            record.ProductName = record.ProductName ?? "";
            record.OriginalWeight = record.OriginalWeight ?? "";
            record.CaseNo = record.CaseNo ?? "";
            record.OrderNumber = record.OrderNumber ?? "";
            record.CustomerName = record.CustomerName ?? "";
            record.Company = record.Company ?? "";
            record.BoxNumber = record.BoxNumber ?? "";
            record.TotalBoxes = record.TotalBoxes ?? "";
            record.Remarks = record.Remarks ?? "";
            record.PersonInCharge = record.PersonInCharge ?? "";

            return record;
        }

        public int GetCount(DateTime? startDate, DateTime? endDate, string productName, string customerName)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT COUNT(1) FROM LargeScaleRecords lr
                                INNER JOIN Products p ON lr.ProductId = p.Id
                                WHERE 1=1";
                var parameters = new List<SQLiteParameter>();

                if (startDate.HasValue)
                {
                    query += " AND lr.WeighTime >= @StartDate";
                    parameters.Add(new SQLiteParameter("@StartDate", startDate.Value));
                }
                if (endDate.HasValue)
                {
                    query += " AND lr.WeighTime <= @EndDate";
                    parameters.Add(new SQLiteParameter("@EndDate", endDate.Value.AddDays(1)));
                }
                if (!string.IsNullOrEmpty(productName))
                {
                    query += " AND lr.ProductName LIKE @ProductName";
                    parameters.Add(new SQLiteParameter("@ProductName", $"%{productName}%"));
                }
                if (!string.IsNullOrEmpty(customerName))
                {
                    query += " AND p.CustomerName LIKE @CustomerName";
                    parameters.Add(new SQLiteParameter("@CustomerName", $"%{customerName}%"));
                }

                using (var command = new SQLiteCommand(query, connection))
                {
                    foreach (var param in parameters)
                    {
                        command.Parameters.Add(param);
                    }
                    return Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }

        public List<LargeScaleRecord> GetRecordsPaged(DateTime? startDate, DateTime? endDate, string productName, string customerName, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            int offset = (page - 1) * pageSize;

            var records = new List<LargeScaleRecord>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT lr.* FROM LargeScaleRecords lr
                                INNER JOIN Products p ON lr.ProductId = p.Id
                                WHERE 1=1";
                var parameters = new List<SQLiteParameter>();

                if (startDate.HasValue)
                {
                    query += " AND lr.WeighTime >= @StartDate";
                    parameters.Add(new SQLiteParameter("@StartDate", startDate.Value));
                }
                if (endDate.HasValue)
                {
                    query += " AND lr.WeighTime <= @EndDate";
                    parameters.Add(new SQLiteParameter("@EndDate", endDate.Value.AddDays(1)));
                }
                if (!string.IsNullOrEmpty(productName))
                {
                    query += " AND lr.ProductName LIKE @ProductName";
                    parameters.Add(new SQLiteParameter("@ProductName", $"%{productName}%"));
                }
                if (!string.IsNullOrEmpty(customerName))
                {
                    query += " AND p.CustomerName LIKE @CustomerName";
                    parameters.Add(new SQLiteParameter("@CustomerName", $"%{customerName}%"));
                }

                query += " ORDER BY lr.WeighTime DESC LIMIT @Limit OFFSET @Offset";

                using (var command = new SQLiteCommand(query, connection))
                {
                    foreach (var param in parameters)
                    {
                        command.Parameters.Add(param);
                    }
                    command.Parameters.AddWithValue("@Limit", pageSize);
                    command.Parameters.AddWithValue("@Offset", offset);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            records.Add(MapLargeRecord(reader));
                        }
                    }
                }
            }
            return records;
        }

        public void Add(LargeScaleRecord record)
        {
            try
            {
                using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
                {
                    connection.Open();
                    string query = @"INSERT INTO LargeScaleRecords 
                                    (ProductId, ProductName, TotalWeight, CorrectedWeight, IsQualified, WeighTime, CorrectedTime, OriginalWeight, Quantity, CaseNo,
                                     OrderNumber, CustomerName, Company, BoxNumber, TotalBoxes, Remarks, LabelDate, PersonInCharge)
                                    VALUES (@ProductId, @ProductName, @TotalWeight, @CorrectedWeight, @IsQualified, @WeighTime, @CorrectedTime, @OriginalWeight, @Quantity, @CaseNo,
                                            @OrderNumber, @CustomerName, @Company, @BoxNumber, @TotalBoxes, @Remarks, @LabelDate, @PersonInCharge)";
                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ProductId", record.ProductId);
                        command.Parameters.AddWithValue("@ProductName", record.ProductName ?? "");
                        command.Parameters.AddWithValue("@TotalWeight", record.TotalWeight);
                        command.Parameters.AddWithValue("@CorrectedWeight", record.CorrectedWeight.HasValue ? (object)record.CorrectedWeight.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@IsQualified", record.IsQualified ? 1 : 0);
                        command.Parameters.AddWithValue("@WeighTime", record.WeighTime);
                        command.Parameters.AddWithValue("@CorrectedTime", record.CorrectedTime.HasValue ? (object)record.CorrectedTime.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@OriginalWeight", record.OriginalWeight ?? "");
                        command.Parameters.AddWithValue("@Quantity", record.Quantity);
                        command.Parameters.AddWithValue("@CaseNo", record.CaseNo ?? "");
                        command.Parameters.AddWithValue("@OrderNumber", record.OrderNumber ?? "");
                        command.Parameters.AddWithValue("@CustomerName", record.CustomerName ?? "");
                        command.Parameters.AddWithValue("@Company", record.Company ?? "");
                        command.Parameters.AddWithValue("@BoxNumber", record.BoxNumber ?? "");
                        command.Parameters.AddWithValue("@TotalBoxes", record.TotalBoxes ?? "");
                        command.Parameters.AddWithValue("@Remarks", record.Remarks ?? "");
                        command.Parameters.AddWithValue("@LabelDate", record.LabelDate.HasValue ? (object)record.LabelDate.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@PersonInCharge", record.PersonInCharge ?? "");
                        int rowsAffected = command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine($"大称记录已保存: 产品={record.ProductName}, 总重量={record.TotalWeight}kg, 合格={record.IsQualified}, 影响行数={rowsAffected}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存大称记录失败: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"堆栈跟踪: {ex.StackTrace}");
                throw;
            }
        }


        public List<LargeScaleRecord> GetRecords(DateTime? startDate, DateTime? endDate, string productName, string customerName)
        {
            var records = new List<LargeScaleRecord>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT lr.* FROM LargeScaleRecords lr
                                INNER JOIN Products p ON lr.ProductId = p.Id
                                WHERE 1=1";
                var parameters = new List<SQLiteParameter>();

                if (startDate.HasValue)
                {
                    query += " AND lr.WeighTime >= @StartDate";
                    parameters.Add(new SQLiteParameter("@StartDate", startDate.Value));
                }
                if (endDate.HasValue)
                {
                    query += " AND lr.WeighTime <= @EndDate";
                    parameters.Add(new SQLiteParameter("@EndDate", endDate.Value.AddDays(1)));
                }
                if (!string.IsNullOrEmpty(productName))
                {
                    query += " AND lr.ProductName LIKE @ProductName";
                    parameters.Add(new SQLiteParameter("@ProductName", $"%{productName}%"));
                }
                if (!string.IsNullOrEmpty(customerName))
                {
                    query += " AND p.CustomerName LIKE @CustomerName";
                    parameters.Add(new SQLiteParameter("@CustomerName", $"%{customerName}%"));
                }

                query += " ORDER BY lr.WeighTime DESC";

                using (var command = new SQLiteCommand(query, connection))
                {
                    foreach (var param in parameters)
                    {
                        command.Parameters.Add(param);
                    }
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            records.Add(MapLargeRecord(reader));
                        }
                    }
                }
            }
            return records;
        }

        public void Delete(int id)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "DELETE FROM LargeScaleRecords WHERE Id=@Id";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}

