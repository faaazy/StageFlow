using StageFlow.Application.Festivals;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Domain.Festival;

namespace StageFlow.Application.TicketTypes;

public class GetTicketTypesService (
    IFestivalRepository festivalRepository, 
    ITicketTypeRepository ticketTypeRepository)
{
    public async Task<List<TicketType>> GetByFestivalAsync(Guid festivalId)
    {
        var festival = await festivalRepository.GetByIdAsync(festivalId) 
            ?? throw new FestivalNotFoundException();

        return await ticketTypeRepository.GetByFestivalAsync(festival.Id);
    }
}