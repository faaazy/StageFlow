namespace StageFlow.Application.Orders.Exceptions;

public class OrderValidationException(string message) : InvalidOperationException(message);