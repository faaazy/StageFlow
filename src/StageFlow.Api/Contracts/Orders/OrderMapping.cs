using StageFlow.Domain.Orders;

namespace StageFlow.Api.Contracts.Orders;

public class OrderMapping
{
    public static OrderResponse ToResponse(Order order) => new()
    {
        Id = order.Id,
        FestivalId = order.FestivalId,
        Status = order.Status,
        CreatedAt = order.CreatedAt,
        ExpiresAt = order.ExpiresAt,
        TotalPrice = order.Items.Sum(i => i.Quantity * i.UnitPrice),
        Items = order.Items.Select(i => new OrderItemResponse
        {
            Id = i.Id,
            TicketTypeId = i.TicketTypeId,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList()
    };
}