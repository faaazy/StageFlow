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

    public async Task<Order?> GetByIdAsync(Guid id)
    {
        return await dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task UpdateAsync(Order order)
    {
        await dbContext.SaveChangesAsync();
    }

    public async Task<List<Order>> GetByUserAsync(Guid userId)
    {
        return await dbContext.Orders
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Dictionary<Guid, int>> GetReservedQuantitiesAsync(
        IReadOnlyCollection<Guid> ticketTypeIds, 
        DateTime now
    )
    {
        return await dbContext.OrderItems
            .Where(i => ticketTypeIds.Contains(i.TicketTypeId))
            .Where(i => i.Order.Status == OrderStatus.Confirmed 
                || (i.Order.Status == OrderStatus.Reserved && i.Order.ExpiresAt > now ))
            .GroupBy(i => i.TicketTypeId)
            .Select(g => new {TicketTypeId = g.Key, Quantity =  g.Sum(i => i.Quantity) })
            .ToDictionaryAsync(x => x.TicketTypeId, x => x.Quantity);
    }
}