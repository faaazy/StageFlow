using StageFlow.Application.Orders.Exceptions;
using StageFlow.Domain.Orders;

namespace StageFlow.Application.Orders;

public class ConfirmOrderService (IOrderRepository orderRepository, TimeProvider timeProvider)
{
    public async Task<Order> ConfirmAsync(Guid orderId, Guid userId)
    {
        var order = await orderRepository.GetByIdAsync(orderId);

        if(order == null || order.UserId != userId) 
            throw new OrderNotFoundException();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            order.Confirm(now);
        }
        catch (InvalidOperationException ex)
        {
            throw new OrderStateException(ex.Message);
        }

        await orderRepository.UpdateAsync(order);

        return order;
    }
}