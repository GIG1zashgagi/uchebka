using Microsoft.Data.SqlClient;
using uchebka.Models;

namespace VeloDrive
{
    public static class DataAccess
    {
        private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=VeloDrive;Integrated Security=True;TrustServerCertificate=True;";

        private static SqlConnection OpenConnection()
        {
            SqlConnection connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }


        public static User Authorize(string login, string password)
        {
            string sql = @"SELECT u.UserId, u.FullName, r.RoleName
                           FROM Users u
                           JOIN Roles r ON r.RoleId = u.RoleId
                           WHERE u.Login = @login AND u.Password = @password";

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@login", login);
                command.Parameters.AddWithValue("@password", password);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    User user = new User();
                    user.UserId = reader.GetInt32(0);
                    user.FullName = reader.GetString(1);
                    user.RoleName = reader.GetString(2);
                    return user;
                }
            }
        }


        private const string ProductSelect = @"
            SELECT p.ProductId, p.Article, p.ProductName,
                   p.CategoryId, c.CategoryName,
                   p.Description,
                   p.ManufacturerId, m.ManufacturerName,
                   p.SupplierId, s.SupplierName,
                   p.UnitId, un.UnitName,
                   p.Price, p.Discount, p.StockQuantity, p.Photo
            FROM Products p
            JOIN Categories c ON c.CategoryId = p.CategoryId
            JOIN Manufacturers m ON m.ManufacturerId = p.ManufacturerId
            JOIN Suppliers s ON s.SupplierId = p.SupplierId
            JOIN Units un ON un.UnitId = p.UnitId ";

        public static List<Product> GetProducts()
        {
            List<Product> products = new List<Product>();

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(ProductSelect + "ORDER BY p.ProductId", connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    products.Add(ReadProduct(reader));
                }
            }

            return products;
        }

        public static Product GetProduct(int productId)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(ProductSelect + "WHERE p.ProductId = @id", connection))
            {
                command.Parameters.AddWithValue("@id", productId);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return ReadProduct(reader);
                    }
                }
            }

            return null;
        }

        private static Product ReadProduct(SqlDataReader reader)
        {
            Product product = new Product();
            product.ProductId = reader.GetInt32(0);
            product.Article = reader.GetString(1);
            product.ProductName = reader.GetString(2);
            product.CategoryId = reader.GetInt32(3);
            product.CategoryName = reader.GetString(4);
            product.Description = reader.IsDBNull(5) ? "" : reader.GetString(5);
            product.ManufacturerId = reader.GetInt32(6);
            product.ManufacturerName = reader.GetString(7);
            product.SupplierId = reader.GetInt32(8);
            product.SupplierName = reader.GetString(9);
            product.UnitId = reader.GetInt32(10);
            product.UnitName = reader.GetString(11);
            product.Price = reader.GetDecimal(12);
            product.Discount = reader.GetDecimal(13);
            product.StockQuantity = reader.GetInt32(14);
            product.Photo = reader.IsDBNull(15) ? null : reader.GetString(15);
            return product;
        }

        public static int GetNextProductId()
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand("SELECT ISNULL(MAX(ProductId), 0) + 1 FROM Products", connection))
            {
                return (int)command.ExecuteScalar();
            }
        }

        public static bool ProductIsInOrders(int productId)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand("SELECT COUNT(*) FROM OrderItems WHERE ProductId = @id", connection))
            {
                command.Parameters.AddWithValue("@id", productId);
                return (int)command.ExecuteScalar() > 0;
            }
        }

        public static void DeleteProduct(int productId)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand("DELETE FROM Products WHERE ProductId = @id", connection))
            {
                command.Parameters.AddWithValue("@id", productId);
                command.ExecuteNonQuery();
            }
        }

        public static void SaveProduct(Product product)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    product.ManufacturerId = GetOrCreate(connection, transaction, "Manufacturers", "ManufacturerId", "ManufacturerName", product.ManufacturerName);
                    product.UnitId = GetOrCreate(connection, transaction, "Units", "UnitId", "UnitName", product.UnitName);

                    string sql;

                    if (product.ProductId == 0)
                    {
                        sql = @"INSERT INTO Products
                                (Article, ProductName, CategoryId, ManufacturerId, SupplierId, UnitId, Price, Discount, StockQuantity, Description, Photo)
                                VALUES
                                (@article, @name, @category, @manufacturer, @supplier, @unit, @price, @discount, @stock, @description, @photo)";
                    }
                    else
                    {
                        sql = @"UPDATE Products SET
                                Article = @article, ProductName = @name, CategoryId = @category,
                                ManufacturerId = @manufacturer, SupplierId = @supplier, UnitId = @unit,
                                Price = @price, Discount = @discount, StockQuantity = @stock,
                                Description = @description, Photo = @photo
                                WHERE ProductId = @id";
                    }

                    using (SqlCommand command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@article", product.Article);
                        command.Parameters.AddWithValue("@name", product.ProductName);
                        command.Parameters.AddWithValue("@category", product.CategoryId);
                        command.Parameters.AddWithValue("@manufacturer", product.ManufacturerId);
                        command.Parameters.AddWithValue("@supplier", product.SupplierId);
                        command.Parameters.AddWithValue("@unit", product.UnitId);
                        command.Parameters.AddWithValue("@price", product.Price);
                        command.Parameters.AddWithValue("@discount", product.Discount);
                        command.Parameters.AddWithValue("@stock", product.StockQuantity);
                        command.Parameters.AddWithValue("@description", product.Description ?? "");
                        command.Parameters.AddWithValue("@photo", (object)product.Photo ?? DBNull.Value);
                        command.Parameters.AddWithValue("@id", product.ProductId);
                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private static int GetOrCreate(SqlConnection connection, SqlTransaction transaction,
                                       string table, string idColumn, string nameColumn, string name)
        {
            string selectSql = "SELECT " + idColumn + " FROM " + table + " WHERE " + nameColumn + " = @name";

            using (SqlCommand select = new SqlCommand(selectSql, connection, transaction))
            {
                select.Parameters.AddWithValue("@name", name);
                object found = select.ExecuteScalar();

                if (found != null)
                {
                    return (int)found;
                }
            }

            string insertSql = "INSERT INTO " + table + " (" + nameColumn + ") OUTPUT INSERTED." + idColumn + " VALUES (@name)";

            using (SqlCommand insert = new SqlCommand(insertSql, connection, transaction))
            {
                insert.Parameters.AddWithValue("@name", name);
                return (int)insert.ExecuteScalar();
            }
        }


        private static List<LookupItem> GetLookup(string table, string idColumn, string nameColumn)
        {
            List<LookupItem> items = new List<LookupItem>();
            string sql = "SELECT " + idColumn + ", " + nameColumn + " FROM " + table + " ORDER BY " + nameColumn;

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    LookupItem item = new LookupItem();
                    item.Id = reader.GetInt32(0);
                    item.Name = reader.GetString(1);
                    items.Add(item);
                }
            }

            return items;
        }

        public static List<LookupItem> GetCategories()
        {
            return GetLookup("Categories", "CategoryId", "CategoryName");
        }

        public static List<LookupItem> GetSuppliers()
        {
            return GetLookup("Suppliers", "SupplierId", "SupplierName");
        }

        public static List<LookupItem> GetManufacturers()
        {
            return GetLookup("Manufacturers", "ManufacturerId", "ManufacturerName");
        }

        public static List<LookupItem> GetUnits()
        {
            return GetLookup("Units", "UnitId", "UnitName");
        }

        public static List<LookupItem> GetStatuses()
        {
            return GetLookup("OrderStatuses", "StatusId", "StatusName");
        }

        public static List<LookupItem> GetPickupPoints()
        {
            return GetLookup("PickupPoints", "PickupPointId", "Address");
        }

        public static List<LookupItem> GetClients()
        {
            return GetLookup("Users", "UserId", "FullName");
        }


        private const string OrderSelect = @"
            SELECT o.OrderId, o.OrderDate, o.DeliveryDate,
                   o.PickupPointId, pp.Address,
                   o.UserId, u.FullName,
                   o.ReceiveCode,
                   o.StatusId, st.StatusName,
                   (SELECT STRING_AGG(p.Article + ', ' + CAST(oi.Quantity AS NVARCHAR(10)), ', ')
                           WITHIN GROUP (ORDER BY oi.OrderItemId)
                    FROM OrderItems oi
                    JOIN Products p ON p.ProductId = oi.ProductId
                    WHERE oi.OrderId = o.OrderId) AS OrderArticle
            FROM Orders o
            JOIN PickupPoints pp ON pp.PickupPointId = o.PickupPointId
            JOIN Users u ON u.UserId = o.UserId
            JOIN OrderStatuses st ON st.StatusId = o.StatusId ";

        public static List<Order> GetOrders()
        {
            List<Order> orders = new List<Order>();

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(OrderSelect + "ORDER BY o.OrderId", connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    orders.Add(ReadOrder(reader));
                }
            }

            return orders;
        }

        public static Order GetOrder(int orderId)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(OrderSelect + "WHERE o.OrderId = @id", connection))
            {
                command.Parameters.AddWithValue("@id", orderId);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return ReadOrder(reader);
                    }
                }
            }

            return null;
        }

        private static Order ReadOrder(SqlDataReader reader)
        {
            Order order = new Order();
            order.OrderId = reader.GetInt32(0);
            order.OrderDate = reader.GetDateTime(1);
            order.DeliveryDate = reader.GetDateTime(2);
            order.PickupPointId = reader.GetInt32(3);
            order.Address = reader.GetString(4);
            order.UserId = reader.GetInt32(5);
            order.ClientName = reader.GetString(6);
            order.ReceiveCode = reader.GetInt32(7);
            order.StatusId = reader.GetInt32(8);
            order.StatusName = reader.GetString(9);
            order.OrderArticle = reader.IsDBNull(10) ? "" : reader.GetString(10);
            return order;
        }

        public static HashSet<string> GetAllArticles()
        {
            HashSet<string> articles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand("SELECT Article FROM Products", connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    articles.Add(reader.GetString(0));
                }
            }

            return articles;
        }

        public static void SaveOrder(Order order, List<OrderLine> lines)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int orderId = order.OrderId;

                    if (orderId == 0)
                    {
                        string codeSql = "SELECT ISNULL(MAX(ReceiveCode), 900) + 1 FROM Orders";

                        using (SqlCommand codeCommand = new SqlCommand(codeSql, connection, transaction))
                        {
                            order.ReceiveCode = (int)codeCommand.ExecuteScalar();
                        }

                        string insertSql = @"INSERT INTO Orders (OrderDate, DeliveryDate, PickupPointId, UserId, ReceiveCode, StatusId)
                                             OUTPUT INSERTED.OrderId
                                             VALUES (@orderDate, @deliveryDate, @pickup, @user, @code, @status)";

                        using (SqlCommand insert = new SqlCommand(insertSql, connection, transaction))
                        {
                            AddOrderParameters(insert, order);
                            orderId = (int)insert.ExecuteScalar();
                        }
                    }
                    else
                    {
                        string updateSql = @"UPDATE Orders SET OrderDate = @orderDate, DeliveryDate = @deliveryDate,
                                             PickupPointId = @pickup, UserId = @user, StatusId = @status
                                             WHERE OrderId = @id";

                        using (SqlCommand update = new SqlCommand(updateSql, connection, transaction))
                        {
                            AddOrderParameters(update, order);
                            update.Parameters.AddWithValue("@id", orderId);
                            update.ExecuteNonQuery();
                        }

                        using (SqlCommand deleteItems = new SqlCommand("DELETE FROM OrderItems WHERE OrderId = @id", connection, transaction))
                        {
                            deleteItems.Parameters.AddWithValue("@id", orderId);
                            deleteItems.ExecuteNonQuery();
                        }
                    }

                    string itemSql = @"INSERT INTO OrderItems (OrderId, ProductId, Quantity)
                                       SELECT @orderId, ProductId, @quantity FROM Products WHERE Article = @article";

                    foreach (OrderLine line in lines)
                    {
                        using (SqlCommand itemCommand = new SqlCommand(itemSql, connection, transaction))
                        {
                            itemCommand.Parameters.AddWithValue("@orderId", orderId);
                            itemCommand.Parameters.AddWithValue("@quantity", line.Quantity);
                            itemCommand.Parameters.AddWithValue("@article", line.Article);
                            itemCommand.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private static void AddOrderParameters(SqlCommand command, Order order)
        {
            command.Parameters.AddWithValue("@orderDate", order.OrderDate.Date);
            command.Parameters.AddWithValue("@deliveryDate", order.DeliveryDate.Date);
            command.Parameters.AddWithValue("@pickup", order.PickupPointId);
            command.Parameters.AddWithValue("@user", order.UserId);
            command.Parameters.AddWithValue("@code", order.ReceiveCode);
            command.Parameters.AddWithValue("@status", order.StatusId);
        }

        public static void DeleteOrder(int orderId)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand("DELETE FROM Orders WHERE OrderId = @id", connection))
            {
                command.Parameters.AddWithValue("@id", orderId);
                command.ExecuteNonQuery();
            }
        }
    }
}
