namespace StageFlow.Application.Orders.Exceptions;

public class NotEnoughTicketsException() : InvalidOperationException("No tickets left");