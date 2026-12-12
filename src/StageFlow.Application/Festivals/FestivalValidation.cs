using StageFlow.Application.Festivals.Exceptions;
namespace StageFlow.Application.Festivals;

public static class FestivalValidation
{
    public static void EnsureValidTimeZone(string timeZone)
    {
        if(string.IsNullOrWhiteSpace(timeZone)) 
            throw new FestivalValidationException("Time Zone should not be null");

        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        }
        catch (TimeZoneNotFoundException) 
        {
            throw new FestivalValidationException("Unknown time zone");
        }
        catch (InvalidTimeZoneException)
        {
            throw new FestivalValidationException("Unknown time zone");
        }
    }
}