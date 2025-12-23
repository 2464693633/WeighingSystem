using System;
using System.Collections.Generic;
using System.Data.SQLite;
using WeighingSystem.Database;
using WeighingSystem.Models;

namespace WeighingSystem.Repositories
{
    public class SmallScaleRepository
    {
        public int GetCount(DateTime? startDate, DateTime? endDate, string productName, string customerName)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT COUNT(1) FROM SmallScaleRecords sr
                                INNER JOIN Products p ON sr.ProductId = p.Id
                                WHERE 1=1";
                var parameters = new List<SQLiteParameter>();

                if (startDate.HasValue)
                {
                    query += " AND sr.WeighTime >= @StartDate";
                    parameters.Add(new SQLiteParameter("@StartDate", startDate.Value));
                }
                if (endDate.HasValue)
                {
                    query += " AND sr.WeighTime <= @EndDate";
                    parameters.Add(new SQLiteParameter("@EndDate", endDate.Value.AddDays(1)));
                }
                if (!string.IsNullOrEmpty(productName))
                {
                    query += " AND sr.ProductName LIKE @ProductName";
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
                    return System.Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }

        public List<SmallScaleRecord> GetRecordsPaged(DateTime? startDate, DateTime? endDate, string productName, string customerName, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            int offset = (page - 1) * pageSize;

            var records = new List<SmallScaleRecord>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT sr.* FROM SmallScaleRecords sr
                                INNER JOIN Products p ON sr.ProductId = p.Id
                                WHERE 1=1";
                var parameters = new List<SQLiteParameter>();

                if (startDate.HasValue)
                {
                    query += " AND sr.WeighTime >= @StartDate";
                    parameters.Add(new SQLiteParameter("@StartDate", startDate.Value));
                }
                if (endDate.HasValue)
                {
                    query += " AND sr.WeighTime <= @EndDate";
                    parameters.Add(new SQLiteParameter("@EndDate", endDate.Value.AddDays(1)));
                }
                if (!string.IsNullOrEmpty(productName))
                {
                    query += " AND sr.ProductName LIKE @ProductName";
                    parameters.Add(new SQLiteParameter("@ProductName", $"%{productName}%"));
                }
                if (!string.IsNullOrEmpty(customerName))
                {
                    query += " AND p.CustomerName LIKE @CustomerName";
                    parameters.Add(new SQLiteParameter("@CustomerName", $"%{customerName}%"));
                }

                query += " ORDER BY sr.WeighTime DESC LIMIT @Limit OFFSET @Offset";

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
                            records.Add(new SmallScaleRecord
                            {
                                Id = reader.GetInt32(0),
                                ProductId = reader.GetInt32(1),
                                ProductName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Weight = reader.GetDouble(3),
                                CorrectedWeight = reader.IsDBNull(4) ? null : (double?)reader.GetDouble(4),
                                IsQualified = reader.GetInt32(5) == 1,
                                WeighTime = reader.GetDateTime(6),
                                CorrectedTime = reader.IsDBNull(7) ? null : (DateTime?)reader.GetDateTime(7),
                                OriginalWeight = reader.IsDBNull(8) ? "" : reader.GetString(8)
                            });
                        }
                    }
                }
            }

            return records;
        }

        public int GetCountByProductId(int productId)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT COUNT(1) FROM SmallScaleRecords WHERE ProductId=@ProductId";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ProductId", productId);
                    return System.Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }

        public List<SmallScaleRecord> GetRecordsByProductIdPaged(int productId, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            int offset = (page - 1) * pageSize;

            var records = new List<SmallScaleRecord>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT * FROM SmallScaleRecords
                                 WHERE ProductId=@ProductId
                                 ORDER BY WeighTime DESC
                                 LIMIT @Limit OFFSET @Offset";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ProductId", productId);
                    command.Parameters.AddWithValue("@Limit", pageSize);
                    command.Parameters.AddWithValue("@Offset", offset);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            records.Add(new SmallScaleRecord
                            {
                                Id = reader.GetInt32(0),
                                ProductId = reader.GetInt32(1),
                                ProductName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Weight = reader.GetDouble(3),
                                CorrectedWeight = reader.IsDBNull(4) ? null : (double?)reader.GetDouble(4),
                                IsQualified = reader.GetInt32(5) == 1,
                                WeighTime = reader.GetDateTime(6),
                                CorrectedTime = reader.IsDBNull(7) ? null : (DateTime?)reader.GetDateTime(7),
                                OriginalWeight = reader.IsDBNull(8) ? "" : reader.GetString(8)
                            });
                        }
                    }
                }
            }

            return records;
        }

        public (int total, int qualified, int unqualified) GetQualityStats(DateTime? startDate, DateTime? endDate, string productName)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();

                string where = " WHERE 1=1";
                var parameters = new List<SQLiteParameter>();

                if (startDate.HasValue)
                {
                    where += " AND sr.WeighTime >= @StartDate";
                    parameters.Add(new SQLiteParameter("@StartDate", startDate.Value));
                }
                if (endDate.HasValue)
                {
                    where += " AND sr.WeighTime <= @EndDate";
                    parameters.Add(new SQLiteParameter("@EndDate", endDate.Value.AddDays(1)));
                }
                if (!string.IsNullOrEmpty(productName))
                {
                    where += " AND sr.ProductName LIKE @ProductName";
                    parameters.Add(new SQLiteParameter("@ProductName", $"%{productName}%"));
                }

                string query = $@"
                    SELECT 
                        COUNT(1) AS Total,
                        SUM(CASE WHEN sr.IsQualified = 1 THEN 1 ELSE 0 END) AS Qualified,
                        SUM(CASE WHEN sr.IsQualified = 0 THEN 1 ELSE 0 END) AS Unqualified
                    FROM SmallScaleRecords sr
                    {where}";

                using (var command = new SQLiteCommand(query, connection))
                {
                    foreach (var p in parameters)
                    {
                        command.Parameters.Add(p);
                    }

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int total = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                            int qualified = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                            int unqualified = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                            return (total, qualified, unqualified);
                        }
                    }
                }
            }

            return (0, 0, 0);
        }

        public void Add(SmallScaleRecord record)
        {
            try
            {
                using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
                {
                    connection.Open();
                    string query = @"INSERT INTO SmallScaleRecords 
                                    (ProductId, ProductName, Weight, CorrectedWeight, IsQualified, WeighTime, CorrectedTime, OriginalWeight)
                                    VALUES (@ProductId, @ProductName, @Weight, @CorrectedWeight, @IsQualified, @WeighTime, @CorrectedTime, @OriginalWeight)";
                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ProductId", record.ProductId);
                        command.Parameters.AddWithValue("@ProductName", record.ProductName ?? "");
                        command.Parameters.AddWithValue("@Weight", record.Weight);
                        command.Parameters.AddWithValue("@CorrectedWeight", record.CorrectedWeight.HasValue ? (object)record.CorrectedWeight.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@IsQualified", record.IsQualified ? 1 : 0);
                        command.Parameters.AddWithValue("@WeighTime", record.WeighTime);
                        command.Parameters.AddWithValue("@CorrectedTime", record.CorrectedTime.HasValue ? (object)record.CorrectedTime.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@OriginalWeight", record.OriginalWeight ?? "");
                        int rowsAffected = command.ExecuteNonQuery();
                        System.Diagnostics.Debug.WriteLine($"小称记录已保存: 产品={record.ProductName}, 重量={record.Weight}g, 合格={record.IsQualified}, 影响行数={rowsAffected}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存小称记录失败: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"堆栈跟踪: {ex.StackTrace}");
                throw;
            }
        }


        public List<SmallScaleRecord> GetRecords(DateTime? startDate, DateTime? endDate, string productName, string customerName)
        {
            var records = new List<SmallScaleRecord>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"SELECT sr.* FROM SmallScaleRecords sr
                                INNER JOIN Products p ON sr.ProductId = p.Id
                                WHERE 1=1";
                var parameters = new List<SQLiteParameter>();

                if (startDate.HasValue)
                {
                    query += " AND sr.WeighTime >= @StartDate";
                    parameters.Add(new SQLiteParameter("@StartDate", startDate.Value));
                }
                if (endDate.HasValue)
                {
                    query += " AND sr.WeighTime <= @EndDate";
                    parameters.Add(new SQLiteParameter("@EndDate", endDate.Value.AddDays(1)));
                }
                if (!string.IsNullOrEmpty(productName))
                {
                    query += " AND sr.ProductName LIKE @ProductName";
                    parameters.Add(new SQLiteParameter("@ProductName", $"%{productName}%"));
                }
                if (!string.IsNullOrEmpty(customerName))
                {
                    query += " AND p.CustomerName LIKE @CustomerName";
                    parameters.Add(new SQLiteParameter("@CustomerName", $"%{customerName}%"));
                }

                query += " ORDER BY sr.WeighTime DESC";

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
                            records.Add(new SmallScaleRecord
                            {
                                Id = reader.GetInt32(0),
                                ProductId = reader.GetInt32(1),
                                ProductName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Weight = reader.GetDouble(3),
                                CorrectedWeight = reader.IsDBNull(4) ? null : (double?)reader.GetDouble(4),
                                IsQualified = reader.GetInt32(5) == 1,
                                WeighTime = reader.GetDateTime(6),
                                CorrectedTime = reader.IsDBNull(7) ? null : (DateTime?)reader.GetDateTime(7),
                                OriginalWeight = reader.IsDBNull(8) ? "" : reader.GetString(8)
                            });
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
                string query = "DELETE FROM SmallScaleRecords WHERE Id=@Id";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}

