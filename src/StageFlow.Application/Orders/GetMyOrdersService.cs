using StageFlow.Domain.Orders;

namespace StageFlow.Application.Orders;

public class GetMyOrdersService(IOrderRepository orderRepository)
{
    public async Task<List<Order>> GetByUserAsync(Guid userId)
    {
        var orders = await orderRepository.GetByUserAsync(userId);

        return orders;
    }
}