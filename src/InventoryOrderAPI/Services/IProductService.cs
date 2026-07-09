using InventoryOrderAPI.Common;
using InventoryOrderAPI.DTOs;

namespace InventoryOrderAPI.Services;

public interface IProductService
{
    Task<PagedResult<ProductResponseDto>> GetAllAsync(ProductQueryParams queryParams);
    Task<ProductResponseDto> GetByIdAsync(int productId);
    Task<ProductResponseDto> CreateAsync(ProductCreateDto dto);
    Task<ProductResponseDto> UpdateAsync(int productId, ProductUpdateDto dto);
    Task DeleteAsync(int productId);
}
