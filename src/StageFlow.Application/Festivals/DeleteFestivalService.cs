using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Domain.Festival;

namespace StageFlow.Application.Festivals;

public class DeleteFestivalService(IFestivalRepository festivalRepository)
{
    public async Task DeleteAsync(Guid festivalId, Guid userId)
    {
        var festival = await festivalRepository.GetByIdAsync(festivalId)
            ?? throw new FestivalNotFoundException();

        if (festival.OrganizerId != userId) throw new FestivalAccessDeniedException();

        if(festival.Status != FestivalStatus.Draft) 
            throw new FestivalDeletionNotAllowedException("Only draft festivals can be deleted");

        await festivalRepository.DeleteAsync(festival);
    }
}