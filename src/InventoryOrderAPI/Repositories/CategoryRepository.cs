using Dapper;
using InventoryOrderAPI.Data;
using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CategoryRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Category>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT CategoryId, Name, Description, CreatedAt FROM dbo.Categories ORDER BY Name;";
        return await connection.QueryAsync<Category>(sql);
    }

    public async Task<Category?> GetByIdAsync(int categoryId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT CategoryId, Name, Description, CreatedAt FROM dbo.Categories WHERE CategoryId = @CategoryId;";
        return await connection.QuerySingleOrDefaultAsync<Category>(sql, new { CategoryId = categoryId });
    }
}
