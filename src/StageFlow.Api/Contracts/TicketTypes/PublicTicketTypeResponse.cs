namespace StageFlow.Api.Contracts.TicketTypes;

public class PublicTicketTypeResponse
{
    public Guid Id {get; set;}

    public string Name {get; set;} = "";

    public decimal Price {get; set;}

    public int Available {get; set;}
}