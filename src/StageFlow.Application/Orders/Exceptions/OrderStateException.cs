namespace StageFlow.Application.Orders.Exceptions;

public class OrderStateException(string message) : InvalidOperationException(message);