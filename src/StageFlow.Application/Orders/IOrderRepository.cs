using StageFlow.Domain.Orders;

namespace StageFlow.Application.Orders;

public interface IOrderRepository
{
    Task<Order> AddAsync(Order order);

    Task<int> GetReservedQuantityAsync(Guid ticketTypeId, DateTime now);

    Task<Order?> GetByIdAsync(Guid id);

    Task UpdateAsync(Order order);

    Task<List<Order>> GetByUserAsync(Guid userId);

    Task<Dictionary<Guid, int>> GetReservedQuantitiesAsync(
        IReadOnlyCollection<Guid> ticketTypeIds, 
        DateTime now
    );
}