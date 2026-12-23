using FluentAssertions;
using StageFlow.Domain.Orders;

namespace StageFlow.UnitTests;

public class OrderLifecycleTests
{
    private static readonly DateTime CreatedAt = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Order CreateOrder() =>
        new(Guid.NewGuid(), Guid.NewGuid(), CreatedAt, TimeSpan.FromMinutes(10));

    [Fact]
    public void Confirm_BeforeExpiration_ShouldSetConfirmedStatus()
    {
        var order = CreateOrder();

        order.Confirm(CreatedAt.AddMinutes(5));

        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Confirm_JustBeforeExpiration_ShouldSucceed()
    {
        var order = CreateOrder();

        order.Confirm(order.ExpiresAt.AddTicks(-1));

        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Confirm_ExactlyAtExpiration_ShouldThrow()
    {
        var order = CreateOrder();

        Action act = () => order.Confirm(order.ExpiresAt);

        act.Should().Throw<InvalidOperationException>();
        order.Status.Should().Be(OrderStatus.Reserved);
    }

    [Fact]
    public void Confirm_AfterExpiration_ShouldThrow()
    {
        var order = CreateOrder();

        Action act = () => order.Confirm(CreatedAt.AddMinutes(30));

        act.Should().Throw<InvalidOperationException>();
        order.Status.Should().Be(OrderStatus.Reserved);
    }

    [Fact]
    public void Confirm_AlreadyConfirmedOrder_ShouldThrow()
    {
        var order = CreateOrder();
        order.Confirm(CreatedAt.AddMinutes(1));

        Action act = () => order.Confirm(CreatedAt.AddMinutes(2));

        act.Should().Throw<InvalidOperationException>();
        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Confirm_CancelledOrder_ShouldThrow()
    {
        var order = CreateOrder();
        order.Cancel();

        Action act = () => order.Confirm(CreatedAt.AddMinutes(1));

        act.Should().Throw<InvalidOperationException>();
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_ReservedOrder_ShouldSetCancelledStatus()
    {
        var order = CreateOrder();

        order.Cancel();

        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_ExpiredButNotConfirmedOrder_ShouldSucceed()
    {
        var order = CreateOrder();

        order.Cancel();

        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_ConfirmedOrder_ShouldThrow()
    {
        var order = CreateOrder();
        order.Confirm(CreatedAt.AddMinutes(1));

        Action act = () => order.Cancel();

        act.Should().Throw<InvalidOperationException>();
        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void Cancel_AlreadyCancelledOrder_ShouldThrow()
    {
        var order = CreateOrder();
        order.Cancel();

        Action act = () => order.Cancel();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void IsExpired_ConfirmedOrder_ShouldBeFalseEvenAfterReservationTime()
    {
        var order = CreateOrder();
        order.Confirm(CreatedAt.AddMinutes(1));

        order.IsExpired(CreatedAt.AddHours(5)).Should().BeFalse();
    }

    [Fact]
    public void IsExpired_CancelledOrder_ShouldBeFalse()
    {
        var order = CreateOrder();
        order.Cancel();

        order.IsExpired(CreatedAt.AddHours(5)).Should().BeFalse();
    }
}
