namespace StageFlow.Application.TicketTypes.Exceptions;

public class TicketTypeValidationException(string message) : InvalidOperationException(message);