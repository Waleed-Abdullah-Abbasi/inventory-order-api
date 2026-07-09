using InventoryOrderAPI.DTOs;

namespace InventoryOrderAPI.Services;

public interface IOrderService
{
    Task<OrderResponseDto> GetByIdAsync(int orderId);
    Task<List<OrderResponseDto>> GetByCustomerIdAsync(int customerId);
    Task<OrderResponseDto> PlaceOrderAsync(OrderCreateDto dto);
}
