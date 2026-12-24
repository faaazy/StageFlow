namespace StageFlow.Application.Orders.Exceptions;

public class OrderNotFoundException() : InvalidOperationException("Order not found");