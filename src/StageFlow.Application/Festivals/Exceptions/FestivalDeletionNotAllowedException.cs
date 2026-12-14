namespace StageFlow.Application.Festivals.Exceptions;

public class FestivalDeletionNotAllowedException(string message) 
                : InvalidOperationException(message);