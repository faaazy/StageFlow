using FestivalEntity = StageFlow.Domain.Festival.Festival;

namespace StageFlow.Domain.Orders;

public class Order
{
    public Guid Id {get; private set;}

    public Guid UserId {get; private set;}
    public Guid FestivalId {get; private set;}

    public FestivalEntity Festival {get; set;} = null!;

    public OrderStatus Status {get; private set;}

    public DateTime CreatedAt {get; private set;}
    public DateTime ExpiresAt {get; private set;}

    public ICollection<OrderItem> Items {get; private set;} = [];

    public Order(Guid userId, Guid festivalId, DateTime createdAt, TimeSpan reservationDuration)
    {
        if(userId == Guid.Empty) 
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));

        if(festivalId == Guid.Empty)
            throw new ArgumentException("Festival ID cannot be empty.", nameof(festivalId));

        if(createdAt.Kind != DateTimeKind.Utc) 
            throw new ArgumentException("The time must be in UTC", nameof(createdAt));

        if(reservationDuration <= TimeSpan.Zero) 
            throw new ArgumentException("Reservation duration must be more than zero", nameof(reservationDuration));

        Id = Guid.NewGuid();
        UserId = userId;
        FestivalId = festivalId;
        CreatedAt = createdAt;
        Status = OrderStatus.Reserved;
        ExpiresAt = createdAt + reservationDuration;
    }

    public bool IsExpired(DateTime now)
    {
        if(Status == OrderStatus.Reserved && now >= ExpiresAt)
        {
            return true;
        }

        return false;   
    }

    public void AddItem(Guid ticketTypeId, int quantity, decimal unitPrice)
    {
        if(Status != OrderStatus.Reserved)
            throw new InvalidOperationException("Items can only be added to a reserved order");

        if(ticketTypeId == Guid.Empty) 
            throw new ArgumentException("Ticket type id cannot be empty", nameof(ticketTypeId));
        if(quantity < 1) 
            throw new ArgumentException("Quantity cannot be less than 1", nameof(quantity));
        if(unitPrice < 0) 
            throw new ArgumentException("Unit price cannot be negative", nameof(unitPrice));

        if(Items.Any(i => i.TicketTypeId == ticketTypeId))
            throw new InvalidOperationException("Ticket type is already in the order");

        Items.Add(new OrderItem(Id, ticketTypeId, quantity, unitPrice));
    }

    public void Confirm(DateTime now)
    {
        if(Status != OrderStatus.Reserved)
            throw new InvalidOperationException("Status of the order must be Reserved");

        if(IsExpired(now))
            throw new InvalidOperationException("Reservation has expired");

        Status = OrderStatus.Confirmed;
    }

    public void Cancel()
    {
        if(Status != OrderStatus.Reserved)
            throw new InvalidOperationException("Status of the order must be Reserved");
        
        Status = OrderStatus.Cancelled;
    }
    private Order() { }
}