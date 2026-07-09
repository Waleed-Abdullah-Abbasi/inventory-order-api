using InventoryOrderAPI.Common;
using InventoryOrderAPI.DTOs;
using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public interface IProductRepository
{
    Task<PagedResult<Product>> GetAllAsync(ProductQueryParams queryParams);
    Task<Product?> GetByIdAsync(int productId);
    Task<int> CreateAsync(Product product);
    Task<bool> UpdateAsync(Product product);
    Task<bool> DeleteAsync(int productId);
    Task<bool> SkuExistsAsync(string sku);
}
