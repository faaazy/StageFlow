using StageFlow.Application.Orders.Exceptions;
using StageFlow.Domain.Orders;

namespace StageFlow.Application.Orders;

public class GetOrderService(IOrderRepository orderRepository)
{
    public async Task<Order> GetByIdAsync(Guid orderId, Guid userId)
    {
        var order = await orderRepository.GetByIdAsync(orderId);

        if(order == null || order.UserId != userId) 
            throw new OrderNotFoundException();

        return order;
    }
}