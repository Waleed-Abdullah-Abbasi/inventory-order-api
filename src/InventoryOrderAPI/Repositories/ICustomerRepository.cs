using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByEmailAsync(string email);
    Task<Customer?> GetByIdAsync(int customerId);
    Task<int> CreateAsync(Customer customer);
}
