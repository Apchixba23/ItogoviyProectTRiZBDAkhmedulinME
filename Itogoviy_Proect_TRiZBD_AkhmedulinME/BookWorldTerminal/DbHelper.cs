using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;

namespace BookWorldTerminal
{
    public static class DbHelper
    {
        public static string ConnectionString = @"Server=localhost\SQLEXPRESS;Database=BookStoreDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public static User? Login(string login, string password)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            string sql = @"SELECT u.UserID, u.RoleID, r.RoleName, u.FullName, u.Login 
                           FROM Users u JOIN Roles r ON u.RoleID = r.RoleID 
                           WHERE u.Login = @l AND u.Password = @p";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@l", login);
            cmd.Parameters.AddWithValue("@p", password);
            using var rd = cmd.ExecuteReader();
            if (rd.Read())
            {
                return new User
                {
                    UserID = rd.GetInt32(0),
                    RoleID = rd.GetInt32(1),
                    RoleName = rd.GetString(2),
                    FullName = rd.GetString(3),
                    Login = rd.GetString(4)
                };
            }
            return null;
        }

        public static List<Product> GetProducts()
        {
            var list = new List<Product>();
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            string sql = @"SELECT p.Article, p.ProductName, p.Unit, p.Price, p.Author,
                                  p.ManufacturerID, m.ManufacturerName, c.CategoryName,
                                  p.Discount, p.StockQuantity, p.Description, p.Photo
                           FROM Products p
                           JOIN Manufacturers m ON p.ManufacturerID = m.ManufacturerID
                           JOIN Categories c ON p.CategoryID = c.CategoryID";
            using var cmd = new SqlCommand(sql, conn);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                list.Add(new Product
                {
                    Article = rd.GetString(0),
                    ProductName = rd.GetString(1),
                    Unit = rd.GetString(2),
                    Price = rd.GetDecimal(3),
                    Author = rd.GetString(4),
                    ManufacturerID = rd.GetInt32(5),
                    ManufacturerName = rd.GetString(6),
                    CategoryName = rd.GetString(7),
                    Discount = rd.GetInt32(8),
                    StockQuantity = rd.GetInt32(9),
                    Description = rd.IsDBNull(10) ? "Описание отсутствует" : rd.GetString(10),
                    Photo = rd.IsDBNull(11) ? "" : rd.GetString(11)
                });
            }
            return list;
        }

        public static List<string> GetManufacturers()
        {
            var list = new List<string> { "Все производители" };
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT ManufacturerName FROM Manufacturers ORDER BY ManufacturerName", conn);
            using var rd = cmd.ExecuteReader();
            while (rd.Read()) list.Add(rd.GetString(0));
            return list;
        }

        public static (int OrderID, int PickupCode, DateTime OrderDate, DateTime DeliveryDate) CreateOrder(int? userId, List<CartItem> items)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                int pickupCode = new Random().Next(100, 999);
                DateTime orderDate = DateTime.Today;
                bool allInStock = items.All(i => i.Product.StockQuantity >= i.Quantity && i.Product.StockQuantity > 0);
                DateTime deliveryDate = orderDate.AddDays(allInStock ? 3 : 6);

                string insertOrder = @"INSERT INTO Orders (OrderDate, DeliveryDate, UserID, PickupCode, StatusID)
                                       OUTPUT INSERTED.OrderID
                                       VALUES (@od, @dd, @uid, @code, 1)";
                int orderId;
                using (var cmd = new SqlCommand(insertOrder, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@od", orderDate);
                    cmd.Parameters.AddWithValue("@dd", deliveryDate);
                    cmd.Parameters.AddWithValue("@uid", (object?)userId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@code", pickupCode);
                    orderId = (int)cmd.ExecuteScalar();
                }

                foreach (var item in items)
                {
                    using var cmdItem = new SqlCommand("INSERT INTO OrderItems (OrderID, Article, Quantity) VALUES (@oid, @art, @qty)", conn, tx);
                    cmdItem.Parameters.AddWithValue("@oid", orderId);
                    cmdItem.Parameters.AddWithValue("@art", item.Product.Article);
                    cmdItem.Parameters.AddWithValue("@qty", item.Quantity);
                    cmdItem.ExecuteNonQuery();

                    using var cmdStock = new SqlCommand("UPDATE Products SET StockQuantity = CASE WHEN StockQuantity >= @qty THEN StockQuantity - @qty ELSE 0 END WHERE Article = @art", conn, tx);
                    cmdStock.Parameters.AddWithValue("@qty", item.Quantity);
                    cmdStock.Parameters.AddWithValue("@art", item.Product.Article);
                    cmdStock.ExecuteNonQuery();
                }

                tx.Commit();
                return (orderId, pickupCode, orderDate, deliveryDate);
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public static List<OrderView> GetOrders()
        {
            var list = new List<OrderView>();
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            string sql = @"SELECT o.OrderID, o.OrderDate, o.DeliveryDate, ISNULL(u.FullName, N'Гость'),
                                  o.PickupCode, o.StatusID, s.StatusName
                           FROM Orders o
                           LEFT JOIN Users u ON o.UserID = u.UserID
                           JOIN OrderStatuses s ON o.StatusID = s.StatusID
                           ORDER BY o.OrderID DESC";
            using (var cmd = new SqlCommand(sql, conn))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    list.Add(new OrderView
                    {
                        OrderID = rd.GetInt32(0),
                        OrderDate = rd.GetDateTime(1),
                        DeliveryDate = rd.IsDBNull(2) ? null : rd.GetDateTime(2),
                        ClientName = rd.GetString(3),
                        PickupCode = rd.GetInt32(4),
                        StatusID = rd.GetInt32(5),
                        StatusName = rd.GetString(6)
                    });
                }
            }

            foreach (var ord in list)
            {
                string itemsSql = @"SELECT p.ProductName, oi.Quantity 
                                    FROM OrderItems oi JOIN Products p ON oi.Article = p.Article 
                                    WHERE oi.OrderID = @oid";
                using var cmd2 = new SqlCommand(itemsSql, conn);
                cmd2.Parameters.AddWithValue("@oid", ord.OrderID);
                using var rd2 = cmd2.ExecuteReader();
                var parts = new List<string>();
                while (rd2.Read()) parts.Add($"{rd2.GetString(0)} ({rd2.GetInt32(1)} шт.)");
                ord.ItemsSummary = string.Join("; ", parts);
            }
            return list;
        }

        public static Dictionary<int, string> GetStatuses()
        {
            var dict = new Dictionary<int, string>();
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT StatusID, StatusName FROM OrderStatuses", conn);
            using var rd = cmd.ExecuteReader();
            while (rd.Read()) dict[rd.GetInt32(0)] = rd.GetString(1);
            return dict;
        }

        public static void UpdateOrder(int orderId, int statusId, DateTime? deliveryDate)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            string sql = "UPDATE Orders SET StatusID = @sid, DeliveryDate = @dd WHERE OrderID = @oid";
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@sid", statusId);
            cmd.Parameters.AddWithValue("@dd", (object?)deliveryDate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@oid", orderId);
            cmd.ExecuteNonQuery();
        }
    }
}
