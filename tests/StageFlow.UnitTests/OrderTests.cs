using FluentAssertions;
using StageFlow.Domain.Orders;

namespace StageFlow.UnitTests;

public class OrderTests
{
    private static readonly DateTime CreatedAt = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(10);

    private static Order CreateOrder() =>
        new(Guid.NewGuid(), Guid.NewGuid(), CreatedAt, Duration);

    [Fact]
    public void OrderWithValidData_ShouldBeReservedWithExpirationTime()
    {
        var userId = Guid.NewGuid();
        var festivalId = Guid.NewGuid();

        var order = new Order(userId, festivalId, CreatedAt, Duration);

        order.Id.Should().NotBe(Guid.Empty);
        order.UserId.Should().Be(userId);
        order.FestivalId.Should().Be(festivalId);
        order.Status.Should().Be(OrderStatus.Reserved);
        order.CreatedAt.Should().Be(CreatedAt);
        order.ExpiresAt.Should().Be(CreatedAt.AddMinutes(10));
        order.Items.Should().BeEmpty();
    }

    [Fact]
    public void OrderWithEmptyUserId_ShouldThrow()
    {
        Action act = () => new Order(Guid.Empty, Guid.NewGuid(), CreatedAt, Duration);

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("userId");
    }

    [Fact]
    public void OrderWithEmptyFestivalId_ShouldThrow()
    {
        Action act = () => new Order(Guid.NewGuid(), Guid.Empty, CreatedAt, Duration);

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("festivalId");
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void OrderWithNonUtcCreationTime_ShouldThrow(DateTimeKind kind)
    {
        var createdAt = new DateTime(2027, 1, 1, 12, 0, 0, kind);

        Action act = () => new Order(Guid.NewGuid(), Guid.NewGuid(), createdAt, Duration);

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("createdAt");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void OrderWithNonPositiveReservationDuration_ShouldThrow(int minutes)
    {
        Action act = () => new Order(
            Guid.NewGuid(), Guid.NewGuid(), CreatedAt, TimeSpan.FromMinutes(minutes));

        act.Should().Throw<ArgumentException>()
            .Which.ParamName.Should().Be("reservationDuration");
    }

    [Fact]
    public void IsExpired_BeforeExpirationTime_ShouldBeFalse()
    {
        var order = CreateOrder();

        order.IsExpired(CreatedAt.AddMinutes(9).AddSeconds(59)).Should().BeFalse();
    }

    [Fact]
    public void IsExpired_ExactlyAtExpirationTime_ShouldBeTrue()
    {
        var order = CreateOrder();

        order.IsExpired(order.ExpiresAt).Should().BeTrue();
    }

    [Fact]
    public void IsExpired_AfterExpirationTime_ShouldBeTrue()
    {
        var order = CreateOrder();

        order.IsExpired(CreatedAt.AddMinutes(11)).Should().BeTrue();
    }

    [Fact]
    public void AddItem_WithValidData_ShouldAddItemToOrder()
    {
        var order = CreateOrder();
        var ticketTypeId = Guid.NewGuid();

        order.AddItem(ticketTypeId, 3, 49.90m);

        var item = order.Items.Should().ContainSingle().Subject;
        item.OrderId.Should().Be(order.Id);
        item.TicketTypeId.Should().Be(ticketTypeId);
        item.Quantity.Should().Be(3);
        item.UnitPrice.Should().Be(49.90m);
    }

    [Fact]
    public void AddItem_WithDifferentTicketTypes_ShouldAddAllItems()
    {
        var order = CreateOrder();

        order.AddItem(Guid.NewGuid(), 1, 10m);
        order.AddItem(Guid.NewGuid(), 2, 20m);

        order.Items.Should().HaveCount(2);
    }

    [Fact]
    public void AddItem_WithZeroUnitPrice_ShouldBeAllowed()
    {
        var order = CreateOrder();

        order.AddItem(Guid.NewGuid(), 1, 0m);

        order.Items.Should().ContainSingle();
    }

    [Fact]
    public void AddItem_WithEmptyTicketTypeId_ShouldThrow()
    {
        var order = CreateOrder();

        Action act = () => order.AddItem(Guid.Empty, 1, 10m);

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("ticketTypeId");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithQuantityLessThanOne_ShouldThrow(int quantity)
    {
        var order = CreateOrder();

        Action act = () => order.AddItem(Guid.NewGuid(), quantity, 10m);

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("quantity");
    }

    [Fact]
    public void AddItem_WithNegativeUnitPrice_ShouldThrow()
    {
        var order = CreateOrder();

        Action act = () => order.AddItem(Guid.NewGuid(), 1, -0.01m);

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("unitPrice");
    }

    [Fact]
    public void AddItem_WithSameTicketTypeTwice_ShouldThrow()
    {
        var order = CreateOrder();
        var ticketTypeId = Guid.NewGuid();
        order.AddItem(ticketTypeId, 1, 10m);

        Action act = () => order.AddItem(ticketTypeId, 2, 10m);

        act.Should().Throw<InvalidOperationException>();
        order.Items.Should().ContainSingle();
    }
}
