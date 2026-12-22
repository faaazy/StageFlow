using StageFlow.Domain.Orders;

namespace StageFlow.Api.Contracts.Orders;

public class OrderResponse
{
    public Guid Id {get; set;}

    public Guid FestivalId {get; set;}

    public OrderStatus Status {get; set;}

    public DateTime CreatedAt {get; set;}
    public DateTime ExpiresAt {get; set;}

    public decimal TotalPrice {get; set;}

    public List<OrderItemResponse> Items {get; set;} = [];
}