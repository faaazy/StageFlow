using Microsoft.EntityFrameworkCore;
using StageFlow.Application.Orders;
using StageFlow.Domain.Orders;
using StageFlow.Infrastructure.Persistence;

namespace StageFlow.Infrastructure.Orders;

public class OrderRepository(AppDbContext dbContext): IOrderRepository
{
    public async Task<Order> AddAsync(Order order)
    {
        await dbContext.Orders.AddAsync(order);

        await dbContext.SaveChangesAsync();

        return order;
    }

    public async Task<int> GetReservedQuantityAsync(Guid ticketTypeId, DateTime now)
    {
        return await dbContext.OrderItems
            .Where(i => i.TicketTypeId == ticketTypeId)
            .Where(i => i.Order.Status == OrderStatus.Confirmed 
                || (i.Order.Status == OrderStatus.Reserved && i.Order.ExpiresAt > now ))
            .SumAsync(i => i.Quantity);
    }
}