using InventoryOrderAPI.Models;

namespace InventoryOrderAPI.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int orderId);
    Task<List<Order>> GetByCustomerIdAsync(int customerId);
    Task<int> CreateOrderWithItemsAsync(int customerId, List<(int ProductId, int Quantity)> items);
}
