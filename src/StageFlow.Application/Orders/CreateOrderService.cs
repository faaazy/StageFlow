using StageFlow.Application.Festivals;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Application.Orders.Exceptions;
using StageFlow.Application.TicketTypes;
using StageFlow.Domain.Orders;
using StageFlow.Domain.Festival;
using StageFlow.Application.TicketTypes.Exceptions;

namespace StageFlow.Application.Orders;

public class CreateOrderService(
        IFestivalRepository festivalRepository,
        ITicketTypeRepository ticketTypeRepository,
        IOrderRepository orderRepository,
        TimeProvider timeProvider,
        ITransactionRunner transactionRunner
    )
{
    private static readonly TimeSpan ReservationDuration = TimeSpan.FromMinutes(10);
    private const int MaxTicketsPerOrder = 10;

    public async Task<Order> CreateAsync(Guid festivalId, Guid userId, IReadOnlyList<OrderItemRequest> items)
    {
        if(items.Count == 0) 
            throw new OrderValidationException("Amount of order items cannot be zero");

        if(items.Sum(i => i.Quantity) > MaxTicketsPerOrder) 
            throw new OrderValidationException("You cant buy more than 10 tickets");

        var festival = await festivalRepository.GetByIdAsync(festivalId) 
            ?? throw new FestivalNotFoundException();

        if(festival.Status != FestivalStatus.OnSale)
            throw new FestivalNotOnSaleException();

        return await transactionRunner.ExecuteAsync(async () =>
        {
            var ticketTypeIds = items.Select(i => i.TicketTypeId).Distinct().ToList();
            var ticketTypes = await ticketTypeRepository.GetByIdsForUpdateAsync(ticketTypeIds);

            if(ticketTypes.Count != ticketTypeIds.Count || ticketTypes.Any(t => t.FestivalId != festivalId))
                throw new TicketTypeNotFoundException();

            var ticketTypeById = ticketTypes.ToDictionary(t => t.Id);

            var now = timeProvider.GetUtcNow().UtcDateTime;

            var order = new Order(userId, festivalId, now, ReservationDuration);

            try
            {
                foreach (var item in items)
                {
                    var ticketType = ticketTypeById[item.TicketTypeId];

                    order.AddItem(item.TicketTypeId, item.Quantity, ticketType.Price);
                }
            }
            catch (ArgumentException ex)
            {
                throw new OrderValidationException(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                throw new OrderValidationException(ex.Message);
            }

            foreach (var item in items)
            {
                var ticketType = ticketTypeById[item.TicketTypeId];
                var reserved = await orderRepository.GetReservedQuantityAsync(item.TicketTypeId, now);
                var available = ticketType.TotalQuantity - reserved;

                if(item.Quantity > available)
                    throw new NotEnoughTicketsException();
            }

            return await orderRepository.AddAsync(order);
        });
    }
}