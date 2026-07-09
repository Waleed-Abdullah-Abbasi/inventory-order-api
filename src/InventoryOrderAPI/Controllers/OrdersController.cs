using InventoryOrderAPI.Common;
using InventoryOrderAPI.DTOs;
using InventoryOrderAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryOrderAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _orderService.GetByIdAsync(id);
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetByCustomer(int customerId)
    {
        var result = await _orderService.GetByCustomerIdAsync(customerId);
        return Ok(ApiResponse<object>.Ok(result));
    }

    // Places an order transactionally: validates stock, creates the order +
    // line items, decrements inventory, and computes the total — all inside
    // one DB transaction in the repository layer.
    [HttpPost]
    public async Task<IActionResult> PlaceOrder([FromBody] OrderCreateDto dto)
    {
        var result = await _orderService.PlaceOrderAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.OrderId }, ApiResponse<object>.Ok(result, "Order placed successfully."));
    }
}
