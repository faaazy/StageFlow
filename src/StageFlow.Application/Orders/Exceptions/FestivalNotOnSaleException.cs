namespace StageFlow.Application.Orders.Exceptions;

public class FestivalNotOnSaleException() 
    : InvalidOperationException("Festival is not on sale");