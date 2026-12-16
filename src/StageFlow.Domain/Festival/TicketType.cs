namespace StageFlow.Domain.Festival;

public class TicketType
{
    public Guid Id {get; private set;}

    public Guid FestivalId {get; set;}
    public Festival Festival {get; set;} = null!;

    public decimal Price {get; private set;}

    public int TotalQuantity {get; private set;}

    public TicketType(string name, decimal price, int totalQuantity, Guid festivalId)
    {
        if(string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("ticket's type name cannot be empty.", nameof(name));

        if(festivalId == Guid.Empty)
            throw new ArgumentException("Festival ID cannot be empty.", nameof(festivalId));

        if(price < 0) 
            throw new ArgumentException("Ticket price cannot be negative", nameof(price));

        if(totalQuantity < 1) 
            throw new ArgumentException("Need to have at least one ticket", nameof(totalQuantity));

        Id = Guid.NewGuid();
        Name = name;
        Price = price;
        TotalQuantity = totalQuantity;
        FestivalId = festivalId;
    }

    public string Name {get; private set;} = "";

    private TicketType() { }
}