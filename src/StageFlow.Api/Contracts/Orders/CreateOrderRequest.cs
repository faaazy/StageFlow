namespace StageFlow.Api.Contracts.Orders;

public class CreateOrderRequest
{
    public List<CreateOrderItemRequest> Items {get; set;} = [];
}