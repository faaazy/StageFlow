using StageFlow.Domain.Festival;

namespace StageFlow.Application.TicketTypes;

public record TicketTypeAvailability(TicketType TicketType, int Available);