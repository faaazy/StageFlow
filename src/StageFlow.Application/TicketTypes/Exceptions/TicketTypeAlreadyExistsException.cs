namespace StageFlow.Application.TicketTypes.Exceptions;

public class TicketTypeAlreadyExistsException(string message) 
    : InvalidOperationException(message);