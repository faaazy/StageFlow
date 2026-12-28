using StageFlow.Domain.Festival;

namespace StageFlow.Application.Festivals;

public class GetPublicFestivalsService(IFestivalRepository festivalRepository)
{
    public async Task<List<Festival>> GetPublicAsync()
    {
        return await festivalRepository.GetOnSaleAsync();
    }
}