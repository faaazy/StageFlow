using StageFlow.Domain.Festival;

namespace StageFlow.Application.TicketTypes;

public interface ITicketTypeRepository
{
    Task<TicketType> AddAsync(TicketType ticketType);

    Task<List<TicketType>> GetByFestivalAsync(Guid festivalId);

    Task<bool> ExistsAsync(Guid festivalId, string name);

    Task<List<TicketType>> GetByIdsAsync(IEnumerable<Guid> ids);

    Task<List<TicketType>> GetByIdsForUpdateAsync(IEnumerable<Guid> ids);
}