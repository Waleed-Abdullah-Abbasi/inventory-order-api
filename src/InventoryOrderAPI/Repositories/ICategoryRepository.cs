using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public interface ICategoryRepository
{
    Task<IEnumerable<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int categoryId);
}
