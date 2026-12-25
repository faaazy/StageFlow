using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StageFlow.Api.Auth;
using StageFlow.Api.Contracts.Orders;
using StageFlow.Application.Orders;
using StageFlow.Application.Orders.Exceptions;

namespace StageFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("orders")]
public class OrderActionsController(
    ConfirmOrderService confirmOrderService,
    CancelOrderService cancelOrderService)
    : ControllerBase
{

    [HttpPost("{orderId:guid}/confirm")]
    public async Task<ActionResult<OrderResponse>> Confirm(Guid orderId)
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            var order = await confirmOrderService.ConfirmAsync(orderId, userId);    

            return Ok(OrderMapping.ToResponse(order));
        }
        catch (OrderNotFoundException orderNotFoundEx)
        {
            return NotFound(orderNotFoundEx.Message);
        }
        catch (OrderStateException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{orderId:guid}/cancel")]
    public async Task<ActionResult<OrderResponse>> Cancel(Guid orderId)
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            var order = await cancelOrderService.CancelAsync(orderId, userId);    

            return Ok(OrderMapping.ToResponse(order));
        }
        catch (OrderNotFoundException orderNotFoundEx)
        {
            return NotFound(orderNotFoundEx.Message);
        }
                catch (OrderStateException ex)
        {
            return Conflict(ex.Message);
        }
    }

    // [HttpGet("{orderId:guid}")]
    // public async Task<ActionResult<OrderResponse>> GetById(Guid orderId)
    // {
    //     try
    //     {
    //         var order = await
    //     }
    //     catch (ex)
    //     {
    //         throw new ;
    //     }
    // }
}