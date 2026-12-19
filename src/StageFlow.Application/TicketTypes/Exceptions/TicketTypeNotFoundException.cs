namespace StageFlow.Application.TicketTypes.Exceptions;

public class TicketTypeNotFoundException() : InvalidOperationException("Ticket type not found");