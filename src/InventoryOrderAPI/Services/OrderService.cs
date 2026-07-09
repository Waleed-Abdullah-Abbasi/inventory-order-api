using InventoryOrderAPI.Common;
using InventoryOrderAPI.DTOs;
using InventoryOrderAPI.Models;
using InventoryOrderAPI.Repositories;

namespace InventoryOrderAPI.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICustomerRepository _customerRepository;

    public OrderService(IOrderRepository orderRepository, ICustomerRepository customerRepository)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
    }

    public async Task<OrderResponseDto> GetByIdAsync(int orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId)
            ?? throw new NotFoundException($"Order with id {orderId} was not found.");

        return MapToDto(order);
    }

    public async Task<List<OrderResponseDto>> GetByCustomerIdAsync(int customerId)
    {
        var orders = await _orderRepository.GetByCustomerIdAsync(customerId);
        return orders.Select(MapToDto).ToList();
    }

    public async Task<OrderResponseDto> PlaceOrderAsync(OrderCreateDto dto)
    {
        if (dto.Items is null || dto.Items.Count == 0)
            throw new AppException("An order must contain at least one item.");

        if (dto.Items.Any(i => i.Quantity <= 0))
            throw new AppException("Item quantities must be greater than zero.");

        var customer = await _customerRepository.GetByIdAsync(dto.CustomerId)
            ?? throw new NotFoundException($"Customer with id {dto.CustomerId} was not found.");

        var lineItems = dto.Items.Select(i => (i.ProductId, i.Quantity)).ToList();

        // All stock validation, inventory decrement, and total calculation
        // happen atomically inside the repository's transaction.
        var orderId = await _orderRepository.CreateOrderWithItemsAsync(dto.CustomerId, lineItems);

        var created = await _orderRepository.GetByIdAsync(orderId)
            ?? throw new AppException("Order was created but could not be retrieved.", 500);

        return MapToDto(created);
    }

    private static OrderResponseDto MapToDto(Order order) => new()
    {
        OrderId = order.OrderId,
        CustomerId = order.CustomerId,
        CustomerName = order.CustomerName ?? string.Empty,
        OrderDate = order.OrderDate,
        Status = order.Status,
        TotalAmount = order.TotalAmount,
        Items = order.Items.Select(i => new OrderItemResponseDto
        {
            ProductId = i.ProductId,
            ProductName = i.ProductName ?? string.Empty,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.LineTotal
        }).ToList()
    };
}
