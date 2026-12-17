namespace StageFlow.Api.Contracts.TicketTypes;

public class CreateTicketTypeRequest
{
    public string Name {get; set;} = "";

    public decimal? Price {get; set;}

    public int TotalQuantity {get; set;}
}