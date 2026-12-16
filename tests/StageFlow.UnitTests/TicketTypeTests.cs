using FluentAssertions;
using StageFlow.Domain.Festival;

namespace StageFlow.UnitTests;

public class TicketTypeTests
{
    [Fact]
    public void TicketTypeWithValidData_ShouldSetProperties()
    {
        var festivalId = Guid.NewGuid();

        var ticketType = new TicketType("VIP", 99.90m, 50, festivalId);

        ticketType.Id.Should().NotBe(Guid.Empty);
        ticketType.Name.Should().Be("VIP");
        ticketType.Price.Should().Be(99.90m);
        ticketType.TotalQuantity.Should().Be(50);
        ticketType.FestivalId.Should().Be(festivalId);
    }

    [Fact]
    public void TicketTypeWithZeroPrice_ShouldBeAllowed()
    {
        var ticketType = new TicketType("Free entry", 0m, 10, Guid.NewGuid());

        ticketType.Price.Should().Be(0m);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TicketTypeWithInvalidName_ShouldThrow(string name)
    {
        Action act = () => new TicketType(name, 10m, 10, Guid.NewGuid());

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("name");
    }

    [Fact]
    public void TicketTypeWithEmptyFestivalId_ShouldThrow()
    {
        Action act = () => new TicketType("VIP", 10m, 10, Guid.Empty);

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("festivalId");
    }

    [Fact]
    public void TicketTypeWithNegativePrice_ShouldThrow()
    {
        Action act = () => new TicketType("VIP", -0.01m, 10, Guid.NewGuid());

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("price");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void TicketTypeWithLessThanOneTicket_ShouldThrow(int totalQuantity)
    {
        Action act = () => new TicketType("VIP", 10m, totalQuantity, Guid.NewGuid());

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("totalQuantity");
    }
}