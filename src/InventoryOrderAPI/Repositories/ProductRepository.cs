using System.Text;
using Dapper;
using InventoryOrderAPI.Common;
using InventoryOrderAPI.Data;
using InventoryOrderAPI.DTOs;
using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    // Whitelist to prevent SQL injection via a dynamic ORDER BY column.
    private static readonly Dictionary<string, string> AllowedSortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Name"] = "p.Name",
        ["Price"] = "p.Price",
        ["StockQuantity"] = "p.StockQuantity",
        ["CreatedAt"] = "p.CreatedAt"
    };

    public ProductRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<PagedResult<Product>> GetAllAsync(ProductQueryParams queryParams)
    {
        using var connection = _connectionFactory.CreateConnection();

        var whereClause = new StringBuilder(" WHERE p.IsActive = 1 ");
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(queryParams.Search))
        {
            whereClause.Append(" AND (p.Name LIKE @Search OR p.Sku LIKE @Search) ");
            parameters.Add("Search", $"%{queryParams.Search}%");
        }

        if (queryParams.CategoryId.HasValue)
        {
            whereClause.Append(" AND p.CategoryId = @CategoryId ");
            parameters.Add("CategoryId", queryParams.CategoryId.Value);
        }

        var sortColumn = AllowedSortColumns.TryGetValue(queryParams.SortBy ?? "Name", out var col)
            ? col
            : "p.Name";
        var sortDirection = queryParams.Descending ? "DESC" : "ASC";

        var page = Math.Max(queryParams.Page, 1);
        var pageSize = Math.Clamp(queryParams.PageSize, 1, 100);

        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        // QueryMultiple: fetch total count + page of data in a single round trip.
        var sql = $@"
            SELECT COUNT(*) FROM dbo.Products p {whereClause};

            SELECT
                p.ProductId, p.Sku, p.Name, p.Description, p.Price,
                p.StockQuantity, p.CategoryId, c.Name AS CategoryName,
                p.IsActive, p.CreatedAt, p.UpdatedAt
            FROM dbo.Products p
            JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
            {whereClause}
            ORDER BY {sortColumn} {sortDirection}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
        ";

        using var multi = await connection.QueryMultipleAsync(sql, parameters);
        var totalCount = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<Product>()).ToList();

        return new PagedResult<Product>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Product?> GetByIdAsync(int productId)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            SELECT
                p.ProductId, p.Sku, p.Name, p.Description, p.Price,
                p.StockQuantity, p.CategoryId, c.Name AS CategoryName,
                p.IsActive, p.CreatedAt, p.UpdatedAt
            FROM dbo.Products p
            JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
            WHERE p.ProductId = @ProductId;
        ";

        return await connection.QuerySingleOrDefaultAsync<Product>(sql, new { ProductId = productId });
    }

    public async Task<int> CreateAsync(Product product)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            INSERT INTO dbo.Products (Sku, Name, Description, Price, StockQuantity, CategoryId, IsActive)
            VALUES (@Sku, @Name, @Description, @Price, @StockQuantity, @CategoryId, 1);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
        ";

        return await connection.QuerySingleAsync<int>(sql, product);
    }

    public async Task<bool> UpdateAsync(Product product)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = @"
            UPDATE dbo.Products
            SET Name = @Name,
                Description = @Description,
                Price = @Price,
                StockQuantity = @StockQuantity,
                CategoryId = @CategoryId,
                IsActive = @IsActive,
                UpdatedAt = SYSUTCDATETIME()
            WHERE ProductId = @ProductId;
        ";

        var rowsAffected = await connection.ExecuteAsync(sql, product);
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(int productId)
    {
        using var connection = _connectionFactory.CreateConnection();

        // Soft delete keeps historical order line items intact.
        const string sql = "UPDATE dbo.Products SET IsActive = 0 WHERE ProductId = @ProductId;";

        var rowsAffected = await connection.ExecuteAsync(sql, new { ProductId = productId });
        return rowsAffected > 0;
    }

    public async Task<bool> SkuExistsAsync(string sku)
    {
        using var connection = _connectionFactory.CreateConnection();

        const string sql = "SELECT COUNT(1) FROM dbo.Products WHERE Sku = @Sku;";
        var count = await connection.ExecuteScalarAsync<int>(sql, new { Sku = sku });
        return count > 0;
    }
}
