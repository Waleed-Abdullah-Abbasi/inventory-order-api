using System.Data;
using Dapper;
using InventoryOrderAPI.Common;
using InventoryOrderAPI.Data;
using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public OrderRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Order?> GetByIdAsync(int orderId)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            SELECT
                o.OrderId, o.CustomerId, cu.FullName AS CustomerName,
                o.OrderDate, o.Status, o.TotalAmount,
                oi.OrderItemId, oi.OrderId, oi.ProductId, p.Name AS ProductName,
                oi.Quantity, oi.UnitPrice
            FROM dbo.Orders o
            JOIN dbo.Customers cu ON cu.CustomerId = o.CustomerId
            LEFT JOIN dbo.OrderItems oi ON oi.OrderId = o.OrderId
            LEFT JOIN dbo.Products p ON p.ProductId = oi.ProductId
            WHERE o.OrderId = @OrderId
            ORDER BY oi.OrderItemId;
        ";

        // Multi-mapping: one round trip returns Order + all its OrderItems.
        // Dapper groups rows by OrderId (splitOn) and we merge items into the parent.
        var orderDict = new Dictionary<int, Order>();

        await connection.QueryAsync<Order, OrderItem, Order>(
            sql,
            (order, item) =>
            {
                if (!orderDict.TryGetValue(order.OrderId, out var existingOrder))
                {
                    existingOrder = order;
                    orderDict[order.OrderId] = existingOrder;
                }

                if (item is not null && item.OrderItemId != 0)
                {
                    existingOrder.Items.Add(item);
                }

                return existingOrder;
            },
            new { OrderId = orderId },
            splitOn: "OrderItemId"
        );

        return orderDict.Values.FirstOrDefault();
    }

    public async Task<List<Order>> GetByCustomerIdAsync(int customerId)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            SELECT
                o.OrderId, o.CustomerId, cu.FullName AS CustomerName,
                o.OrderDate, o.Status, o.TotalAmount,
                oi.OrderItemId, oi.OrderId, oi.ProductId, p.Name AS ProductName,
                oi.Quantity, oi.UnitPrice
            FROM dbo.Orders o
            JOIN dbo.Customers cu ON cu.CustomerId = o.CustomerId
            LEFT JOIN dbo.OrderItems oi ON oi.OrderId = o.OrderId
            LEFT JOIN dbo.Products p ON p.ProductId = oi.ProductId
            WHERE o.CustomerId = @CustomerId
            ORDER BY o.OrderDate DESC, oi.OrderItemId;
        ";

        var orderDict = new Dictionary<int, Order>();

        await connection.QueryAsync<Order, OrderItem, Order>(
            sql,
            (order, item) =>
            {
                if (!orderDict.TryGetValue(order.OrderId, out var existingOrder))
                {
                    existingOrder = order;
                    orderDict[order.OrderId] = existingOrder;
                }

                if (item is not null && item.OrderItemId != 0)
                {
                    existingOrder.Items.Add(item);
                }

                return existingOrder;
            },
            new { CustomerId = customerId },
            splitOn: "OrderItemId"
        );

        return orderDict.Values.OrderByDescending(o => o.OrderDate).ToList();
    }

    public async Task<int> CreateOrderWithItemsAsync(int customerId, List<(int ProductId, int Quantity)> items)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            // Lock and validate stock for every requested product before writing anything.
            const string stockCheckSql = @"
                SELECT ProductId, Price, StockQuantity
                FROM dbo.Products WITH (UPDLOCK, ROWLOCK)
                WHERE ProductId = @ProductId;
            ";

            var lineItems = new List<(int ProductId, int Quantity, decimal UnitPrice)>();

            foreach (var (productId, quantity) in items)
            {
                var product = await connection.QuerySingleOrDefaultAsync<(int ProductId, decimal Price, int StockQuantity)?>(
                    stockCheckSql, new { ProductId = productId }, transaction);

                if (product is null)
                    throw new AppException($"Product {productId} was not found.", 404);

                if (product.Value.StockQuantity < quantity)
                    throw new AppException($"Insufficient stock for product {productId}. Available: {product.Value.StockQuantity}, requested: {quantity}.");

                lineItems.Add((productId, quantity, product.Value.Price));
            }

            const string insertOrderSql = @"
                INSERT INTO dbo.Orders (CustomerId, Status, TotalAmount)
                VALUES (@CustomerId, 'Pending', 0);
                SELECT CAST(SCOPE_IDENTITY() AS INT);
            ";

            var orderId = await connection.QuerySingleAsync<int>(insertOrderSql, new { CustomerId = customerId }, transaction);

            const string insertItemSql = @"
                INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice);
            ";

            const string decrementStockSql = @"
                UPDATE dbo.Products
                SET StockQuantity = StockQuantity - @Quantity, UpdatedAt = SYSUTCDATETIME()
                WHERE ProductId = @ProductId;
            ";

            decimal total = 0;

            foreach (var line in lineItems)
            {
                await connection.ExecuteAsync(insertItemSql, new
                {
                    OrderId = orderId,
                    line.ProductId,
                    line.Quantity,
                    line.UnitPrice
                }, transaction);

                await connection.ExecuteAsync(decrementStockSql, new
                {
                    line.Quantity,
                    line.ProductId
                }, transaction);

                total += line.Quantity * line.UnitPrice;
            }

            const string updateTotalSql = @"
                UPDATE dbo.Orders SET TotalAmount = @Total, Status = 'Confirmed' WHERE OrderId = @OrderId;
            ";

            await connection.ExecuteAsync(updateTotalSql, new { Total = total, OrderId = orderId }, transaction);

            transaction.Commit();
            return orderId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}
