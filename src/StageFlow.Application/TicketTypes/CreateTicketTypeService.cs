using StageFlow.Application.Festivals;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Application.TicketTypes.Exceptions;
using StageFlow.Domain.Festival;

namespace StageFlow.Application.TicketTypes;

public class CreateTicketTypeService(
    ITicketTypeRepository ticketTypeRepository, 
    IFestivalRepository festivalRepository)
{
    public async Task<TicketType> CreateAsync(
            Guid festivalId, 
            Guid userId, 
            string name,
            decimal price, 
            int totalQuantity
        )
    {
        var festival = await festivalRepository.GetByIdAsync(festivalId) 
                ?? throw new FestivalNotFoundException();

        if(festival.OrganizerId != userId) 
            throw new FestivalAccessDeniedException();

        TicketType ticketType;

        try
        {
            ticketType = new TicketType(name.Trim(), price, totalQuantity, festival.Id);
        }
        catch (ArgumentException ex)
        {
            throw new TicketTypeValidationException(ex.Message);
        }

        if(await ticketTypeRepository.ExistsAsync(festival.Id, ticketType.Name))
            throw new TicketTypeAlreadyExistsException("Ticket type with this name already exists");

        return await ticketTypeRepository.AddAsync(ticketType);
    }
}