using System;
using System.Collections.Generic;
using System.Data.SQLite;
using WeighingSystem.Database;
using WeighingSystem.Models;

namespace WeighingSystem.Repositories
{
    public class ProductRepository
    {
        public Product GetById(int id)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT * FROM Products WHERE Id=@Id LIMIT 1";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read()) return null;

                        var product = new Product
                        {
                            Id = reader.GetInt32(0),
                            IsSelected = false
                        };

                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            string columnName = reader.GetName(i);
                            if (reader.IsDBNull(i)) continue;

                            switch (columnName.ToLower())
                            {
                                case "productnumber":
                                    product.ProductNumber = reader.GetString(i);
                                    break;
                                case "productname":
                                    product.ProductName = reader.GetString(i);
                                    break;
                                case "weightmin":
                                    product.WeightMin = reader.GetDouble(i);
                                    break;
                                case "weightmax":
                                    product.WeightMax = reader.GetDouble(i);
                                    break;
                                case "personincharge":
                                    product.PersonInCharge = reader.GetString(i);
                                    break;
                                case "customername":
                                    product.CustomerName = reader.GetString(i);
                                    break;
                                case "remarks":
                                    product.Remarks = reader.GetString(i);
                                    break;
                                case "createtime":
                                    product.CreateTime = reader.GetDateTime(i);
                                    break;
                            }
                        }

                        return product;
                    }
                }
            }
        }

        public int GetCount()
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT COUNT(1) FROM Products";
                using (var command = new SQLiteCommand(query, connection))
                {
                    return System.Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }

        public List<Product> GetPaged(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            int offset = (page - 1) * pageSize;

            var products = new List<Product>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT * FROM Products ORDER BY CreateTime DESC LIMIT @Limit OFFSET @Offset";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Limit", pageSize);
                    command.Parameters.AddWithValue("@Offset", offset);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var product = new Product
                            {
                                Id = reader.GetInt32(0),
                                IsSelected = false
                            };

                            // 根据列名读取数据（兼容新旧表结构）
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string columnName = reader.GetName(i);
                                if (reader.IsDBNull(i)) continue;

                                switch (columnName.ToLower())
                                {
                                    case "productnumber":
                                        product.ProductNumber = reader.GetString(i);
                                        break;
                                    case "productname":
                                        product.ProductName = reader.GetString(i);
                                        break;
                                    case "weightmin":
                                        product.WeightMin = reader.GetDouble(i);
                                        break;
                                    case "weightmax":
                                        product.WeightMax = reader.GetDouble(i);
                                        break;
                                    case "personincharge":
                                        product.PersonInCharge = reader.GetString(i);
                                        break;
                                    case "customername":
                                        product.CustomerName = reader.GetString(i);
                                        break;
                                    case "remarks":
                                        product.Remarks = reader.GetString(i);
                                        break;
                                    case "createtime":
                                        product.CreateTime = reader.GetDateTime(i);
                                        break;
                                }
                            }

                            products.Add(product);
                        }
                    }
                }
            }

            return products;
        }

        public List<Product> GetAll()
        {
            var products = new List<Product>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT * FROM Products ORDER BY CreateTime DESC";
                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var product = new Product
                        {
                            Id = reader.GetInt32(0),
                            IsSelected = false
                        };
                        
                        // 根据列名读取数据（兼容新旧表结构）
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            string columnName = reader.GetName(i);
                            if (reader.IsDBNull(i)) continue;
                            
                            switch (columnName.ToLower())
                            {
                                case "productnumber":
                                    product.ProductNumber = reader.GetString(i);
                                    break;
                                case "productname":
                                    product.ProductName = reader.GetString(i);
                                    break;
                                case "weightmin":
                                    product.WeightMin = reader.GetDouble(i);
                                    break;
                                case "weightmax":
                                    product.WeightMax = reader.GetDouble(i);
                                    break;
                                case "personincharge":
                                    product.PersonInCharge = reader.GetString(i);
                                    break;
                                case "customername":
                                    product.CustomerName = reader.GetString(i);
                                    break;
                                case "remarks":
                                    product.Remarks = reader.GetString(i);
                                    break;
                                case "createtime":
                                    product.CreateTime = reader.GetDateTime(i);
                                    break;
                            }
                        }
                        
                        products.Add(product);
                    }
                }
            }
            return products;
        }

        public void Add(Product product)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"INSERT INTO Products (ProductNumber, ProductName, WeightMin, WeightMax, PersonInCharge, CreateTime) 
                                VALUES (@ProductNumber, @ProductName, @WeightMin, @WeightMax, @PersonInCharge, @CreateTime)";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ProductNumber", product.ProductNumber ?? "");
                    command.Parameters.AddWithValue("@ProductName", product.ProductName);
                    command.Parameters.AddWithValue("@WeightMin", product.WeightMin);
                    command.Parameters.AddWithValue("@WeightMax", product.WeightMax);
                    command.Parameters.AddWithValue("@PersonInCharge", product.PersonInCharge ?? "");
                    command.Parameters.AddWithValue("@CreateTime", DateTime.Now);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void Update(Product product)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"UPDATE Products SET ProductNumber=@ProductNumber, ProductName=@ProductName, 
                                WeightMin=@WeightMin, WeightMax=@WeightMax, PersonInCharge=@PersonInCharge 
                                WHERE Id=@Id";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", product.Id);
                    command.Parameters.AddWithValue("@ProductNumber", product.ProductNumber ?? "");
                    command.Parameters.AddWithValue("@ProductName", product.ProductName);
                    command.Parameters.AddWithValue("@WeightMin", product.WeightMin);
                    command.Parameters.AddWithValue("@WeightMax", product.WeightMax);
                    command.Parameters.AddWithValue("@PersonInCharge", product.PersonInCharge ?? "");
                    command.ExecuteNonQuery();
                }
            }
        }

        public void Delete(int id)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "DELETE FROM Products WHERE Id=@Id";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}

