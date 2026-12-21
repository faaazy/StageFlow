using Microsoft.EntityFrameworkCore;
using StageFlow.Application.TicketTypes;
using StageFlow.Domain.Festival;
using StageFlow.Infrastructure.Persistence;

namespace StageFlow.Infrastructure.TicketTypes;

public class TicketTypeRepository(AppDbContext dbContext) : ITicketTypeRepository
{
    public async Task<TicketType> AddAsync(TicketType ticketType)
    {
        await dbContext.TicketTypes.AddAsync(ticketType);

        await dbContext.SaveChangesAsync();

        return ticketType;
    }

    public async Task<List<TicketType>> GetByFestivalAsync(Guid festivalId)
    {
        return await dbContext.TicketTypes
            .Where(t => t.FestivalId == festivalId)
            .OrderBy(t => t.Name)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<bool> ExistsAsync(Guid festivalId, string name)
    {
        return await dbContext.TicketTypes
            .AnyAsync(t => t.FestivalId == festivalId && t.Name == name);
    }

    public async Task<List<TicketType>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        var idList = ids.ToList();

        return await dbContext.TicketTypes
            .Where(t => idList.Contains(t.Id)).ToListAsync();
    }

    public async Task<List<TicketType>> GetByIdsForUpdateAsync(IEnumerable<Guid> ids)
    {
        var idArray = ids.ToArray();

        return await dbContext.TicketTypes
            .FromSql($"""
                SELECT * FROM "TicketTypes"
                WHERE "Id" = ANY({idArray})
                ORDER BY "Id"
                FOR UPDATE
                """)
            .ToListAsync();
    }
}