namespace StageFlow.Application.Orders;

public record OrderItemRequest(
    Guid TicketTypeId, 
    int Quantity
);