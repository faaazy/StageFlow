namespace StageFlow.Api.Contracts.Orders;

public class OrderItemResponse
{
    public Guid Id {get; set;}

    public Guid TicketTypeId {get; set;}

    public int Quantity {get; set;}
    public decimal UnitPrice {get; set;}
}