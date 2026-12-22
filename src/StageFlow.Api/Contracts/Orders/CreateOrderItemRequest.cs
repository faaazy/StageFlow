namespace StageFlow.Api.Contracts.Orders;

public class CreateOrderItemRequest
{
    public Guid TicketTypeId {get; set;}
    public int Quantity {get; set;}
}