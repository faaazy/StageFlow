using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StageFlow.Api.Auth;
using StageFlow.Api.Contracts.Orders;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Application.Orders;
using StageFlow.Application.Orders.Exceptions;
using StageFlow.Application.TicketTypes.Exceptions;
using StageFlow.Domain.Orders;

namespace StageFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("festivals/{festivalId:guid}/orders")]
public class OrdersController(CreateOrderService createOrderService) : ControllerBase
{
    private static OrderResponse ToResponse(Order order) => new()
    {
        Id = order.Id,
        FestivalId = order.FestivalId,
        Status = order.Status,
        CreatedAt = order.CreatedAt,
        ExpiresAt = order.ExpiresAt,
        TotalPrice = order.Items.Sum(i => i.Quantity * i.UnitPrice),
        Items = order.Items.Select(i => new OrderItemResponse
        {
            Id = i.Id,
            TicketTypeId = i.TicketTypeId,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList()
    };

    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(Guid festivalId, CreateOrderRequest request)
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        var items = request.Items.Select(i => new OrderItemRequest(i.TicketTypeId, i.Quantity)).ToList();

        try
        {
            var order = await createOrderService.CreateAsync(festivalId, userId, items);

            return Created($"/festivals/{festivalId}/orders/{order.Id}", ToResponse(order));
        }
        catch (FestivalNotFoundException notFoundEx)
        {
            return NotFound(notFoundEx.Message);
        }
        catch (TicketTypeNotFoundException ticketNotFoundEx)
        {
            return NotFound(ticketNotFoundEx.Message);
        }
        catch (OrderValidationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (NotEnoughTicketsException ex)
        {
            return Conflict(ex.Message);
        }
        catch (FestivalNotOnSaleException ex)
        {
            return Conflict(ex.Message);
        }

    }
}