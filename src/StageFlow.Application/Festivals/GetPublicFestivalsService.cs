using StageFlow.Domain.Festival;

namespace StageFlow.Application.Festivals;

public class GetPublicFestivalsService(IFestivalRepository festivalRepository)
{
    public async Task<List<Festival>> GetPublicAsync()
    {
        return await festivalRepository.GetOnSaleAsync();
    }

    public async Task<Festival?> GetPublicByIdAsync(Guid id)
    {
        var festival = await festivalRepository.GetByIdAsync(id);

        if(festival is null || festival.Status != FestivalStatus.OnSale) return null;

        return festival;
    }
}