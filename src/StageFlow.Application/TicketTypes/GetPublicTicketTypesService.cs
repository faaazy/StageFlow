using StageFlow.Application.Festivals;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Application.Orders;
using StageFlow.Domain.Festival;

namespace StageFlow.Application.TicketTypes;

public class GetPublicTicketTypesService(
    IFestivalRepository festivalRepository,
    ITicketTypeRepository ticketTypeRepository,
    IOrderRepository orderRepository,
    TimeProvider timeProvider
)
{
    public async Task<List<TicketTypeAvailability>> GetByFestivalAsync(Guid festivalId)
    {
        var festival = await festivalRepository.GetByIdAsync(festivalId);

        if(festival is null || festival.Status != FestivalStatus.OnSale) 
            throw new FestivalNotFoundException();

        var ticketTypes = await ticketTypeRepository.GetByFestivalAsync(festivalId);

        var ticketTypeIds = ticketTypes.Select(t => t.Id).ToList();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var reserved = await orderRepository.GetReservedQuantitiesAsync(ticketTypeIds, now);

        var ticketTypesAvailable = ticketTypes
            .Select(t => new TicketTypeAvailability(t, t.TotalQuantity - reserved.GetValueOrDefault(t.Id)))
            .ToList();

        return ticketTypesAvailable;
    }
}