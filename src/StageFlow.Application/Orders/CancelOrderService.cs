using StageFlow.Application.Orders.Exceptions;
using StageFlow.Domain.Orders;

namespace StageFlow.Application.Orders;

public class CancelOrderService (IOrderRepository orderRepository)
{
    public async Task<Order> CancelAsync(Guid orderId, Guid userId)
    {
        var order = await orderRepository.GetByIdAsync(orderId);

        if(order == null || order.UserId != userId) 
            throw new OrderNotFoundException();

        try
        {
            order.Cancel();
        }
        catch (InvalidOperationException ex)
        {
            throw new OrderStateException(ex.Message);
        }

        await orderRepository.UpdateAsync(order);

        return order;
    }
}