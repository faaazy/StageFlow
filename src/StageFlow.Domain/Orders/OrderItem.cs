namespace StageFlow.Domain.Orders;

public class OrderItem
{
    public Guid Id {get; private set;}

    public Guid OrderId {get; private set;}
    public Order Order {get; set;} = null!;

    public Guid TicketTypeId {get; private set;}

    public int Quantity {get; private set;}

    public decimal UnitPrice {get; private set;}

    internal OrderItem(Guid orderId, Guid ticketTypeId, int quantity, decimal unitPrice)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        TicketTypeId = ticketTypeId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    private OrderItem() { }
}