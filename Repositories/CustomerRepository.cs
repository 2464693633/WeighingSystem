using System;
using System.Collections.Generic;
using System.Data.SQLite;
using WeighingSystem.Database;
using WeighingSystem.Models;

namespace WeighingSystem.Repositories
{
    public class CustomerRepository
    {
        public int GetCount()
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT COUNT(1) FROM Customers";
                using (var command = new SQLiteCommand(query, connection))
                {
                    return System.Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }

        public List<Customer> GetPaged(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            int offset = (page - 1) * pageSize;

            var customers = new List<Customer>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT * FROM Customers ORDER BY CreateTime DESC LIMIT @Limit OFFSET @Offset";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Limit", pageSize);
                    command.Parameters.AddWithValue("@Offset", offset);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            customers.Add(new Customer
                            {
                                Id = reader.GetInt32(0),
                                OrderNumber = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                CustomerName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Origin = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                Company = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                CreateTime = reader.GetDateTime(5),
                                IsSelected = false
                            });
                        }
                    }
                }
            }

            return customers;
        }

        public List<Customer> GetAll()
        {
            var customers = new List<Customer>();
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "SELECT * FROM Customers ORDER BY CreateTime DESC";
                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        customers.Add(new Customer
                        {
                            Id = reader.GetInt32(0),
                            OrderNumber = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            CustomerName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            Origin = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            Company = reader.IsDBNull(4) ? "" : reader.GetString(4),
                            CreateTime = reader.GetDateTime(5),
                            IsSelected = false
                        });
                    }
                }
            }
            return customers;
        }

        public void Add(Customer customer)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"INSERT INTO Customers (OrderNumber, CustomerName, Origin, Company, CreateTime) 
                                VALUES (@OrderNumber, @CustomerName, @Origin, @Company, @CreateTime)";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@OrderNumber", customer.OrderNumber ?? "");
                    command.Parameters.AddWithValue("@CustomerName", customer.CustomerName ?? "");
                    command.Parameters.AddWithValue("@Origin", customer.Origin ?? "");
                    command.Parameters.AddWithValue("@Company", customer.Company ?? "");
                    command.Parameters.AddWithValue("@CreateTime", DateTime.Now);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void Update(Customer customer)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = @"UPDATE Customers SET OrderNumber=@OrderNumber, CustomerName=@CustomerName, 
                                Origin=@Origin, Company=@Company 
                                WHERE Id=@Id";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", customer.Id);
                    command.Parameters.AddWithValue("@OrderNumber", customer.OrderNumber ?? "");
                    command.Parameters.AddWithValue("@CustomerName", customer.CustomerName ?? "");
                    command.Parameters.AddWithValue("@Origin", customer.Origin ?? "");
                    command.Parameters.AddWithValue("@Company", customer.Company ?? "");
                    command.ExecuteNonQuery();
                }
            }
        }

        public void Delete(int id)
        {
            using (var connection = new SQLiteConnection(DatabaseContext.ConnectionString))
            {
                connection.Open();
                string query = "DELETE FROM Customers WHERE Id=@Id";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}

