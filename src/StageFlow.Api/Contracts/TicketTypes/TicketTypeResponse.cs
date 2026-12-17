namespace StageFlow.Api.Contracts.TicketTypes;

public class TicketTypeResponse
{
    public Guid Id {get; set;}

    public Guid FestivalId {get; set;}

    public string Name {get; set;} = "";

    public decimal Price {get; set;}

    public int TotalQuantity {get; set;}
}