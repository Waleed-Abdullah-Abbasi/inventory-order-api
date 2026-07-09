using Dapper;
using InventoryOrderAPI.Data;
using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CustomerRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Customer?> GetByEmailAsync(string email)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT CustomerId, FullName, Email, PasswordHash, Role, CreatedAt
            FROM dbo.Customers WHERE Email = @Email;
        ";
        return await connection.QuerySingleOrDefaultAsync<Customer>(sql, new { Email = email });
    }

    public async Task<Customer?> GetByIdAsync(int customerId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT CustomerId, FullName, Email, PasswordHash, Role, CreatedAt
            FROM dbo.Customers WHERE CustomerId = @CustomerId;
        ";
        return await connection.QuerySingleOrDefaultAsync<Customer>(sql, new { CustomerId = customerId });
    }

    public async Task<int> CreateAsync(Customer customer)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO dbo.Customers (FullName, Email, PasswordHash, Role)
            VALUES (@FullName, @Email, @PasswordHash, @Role);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
        ";
        return await connection.QuerySingleAsync<int>(sql, customer);
    }
}
