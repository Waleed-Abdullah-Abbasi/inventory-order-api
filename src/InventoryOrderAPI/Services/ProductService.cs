using InventoryOrderAPI.Common;
using InventoryOrderAPI.DTOs;
using InventoryOrderAPI.Models;
using InventoryOrderAPI.Repositories;

namespace InventoryOrderAPI.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<PagedResult<ProductResponseDto>> GetAllAsync(ProductQueryParams queryParams)
    {
        var paged = await _productRepository.GetAllAsync(queryParams);

        return new PagedResult<ProductResponseDto>
        {
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount,
            Items = paged.Items.Select(MapToDto).ToList()
        };
    }

    public async Task<ProductResponseDto> GetByIdAsync(int productId)
    {
        var product = await _productRepository.GetByIdAsync(productId)
            ?? throw new NotFoundException($"Product with id {productId} was not found.");

        return MapToDto(product);
    }

    public async Task<ProductResponseDto> CreateAsync(ProductCreateDto dto)
    {
        if (await _productRepository.SkuExistsAsync(dto.Sku))
            throw new AppException($"A product with SKU '{dto.Sku}' already exists.");

        if (dto.Price <= 0)
            throw new AppException("Price must be greater than zero.");

        var product = new Product
        {
            Sku = dto.Sku,
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            CategoryId = dto.CategoryId
        };

        var newId = await _productRepository.CreateAsync(product);
        var created = await _productRepository.GetByIdAsync(newId)
            ?? throw new AppException("Product was created but could not be retrieved.", 500);

        return MapToDto(created);
    }

    public async Task<ProductResponseDto> UpdateAsync(int productId, ProductUpdateDto dto)
    {
        var existing = await _productRepository.GetByIdAsync(productId)
            ?? throw new NotFoundException($"Product with id {productId} was not found.");

        if (dto.Price <= 0)
            throw new AppException("Price must be greater than zero.");

        existing.Name = dto.Name;
        existing.Description = dto.Description;
        existing.Price = dto.Price;
        existing.StockQuantity = dto.StockQuantity;
        existing.CategoryId = dto.CategoryId;
        existing.IsActive = dto.IsActive;

        var updated = await _productRepository.UpdateAsync(existing);
        if (!updated)
            throw new AppException("Failed to update product.", 500);

        var refreshed = await _productRepository.GetByIdAsync(productId);
        return MapToDto(refreshed!);
    }

    public async Task DeleteAsync(int productId)
    {
        var existing = await _productRepository.GetByIdAsync(productId)
            ?? throw new NotFoundException($"Product with id {productId} was not found.");

        await _productRepository.DeleteAsync(existing.ProductId);
    }

    private static ProductResponseDto MapToDto(Product product) => new()
    {
        ProductId = product.ProductId,
        Sku = product.Sku,
        Name = product.Name,
        Description = product.Description,
        Price = product.Price,
        StockQuantity = product.StockQuantity,
        CategoryName = product.CategoryName ?? string.Empty,
        IsActive = product.IsActive
    };
}
