using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StageFlow.Domain.Festival;
using StageFlow.Domain.Orders;
using StageFlow.Infrastructure.Orders;
using StageFlow.Infrastructure.Persistence;
using StageFlow.Infrastructure.TicketTypes;
using StageFlow.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

namespace StageFlow.IntegrationTests;

public class OrderRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("stageflow_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private AppDbContext _dbContext = null!;
    private OrderRepository _orderRepository = null!;
    private TicketTypeRepository _ticketTypeRepository = null!;
    private Festival _festival = null!;
    private Guid _buyerId;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        optionsBuilder.UseNpgsql(_postgres.GetConnectionString());

        _dbContext = new AppDbContext(optionsBuilder.Options);

        await _dbContext.Database.MigrateAsync();

        _orderRepository = new OrderRepository(_dbContext);
        _ticketTypeRepository = new TicketTypeRepository(_dbContext);

        var organizerId = await TestData.CreateUserAsync(_dbContext);
        _buyerId = await TestData.CreateUserAsync(_dbContext);

        _festival = new Festival
        {
            Id = Guid.NewGuid(),
            OrganizerId = organizerId,
            Name = "Test Festival",
            Location = "Tallinn",
            StartDate = Now,
            EndDate = Now.AddDays(2),
            TimeZone = "Europe/Tallinn"
        };

        _dbContext.Festivals.Add(_festival);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private async Task<TicketType> CreateTicketTypeAsync(string name = "VIP")
    {
        var ticketType = new TicketType(name, 100m, 100, _festival.Id);

        _dbContext.TicketTypes.Add(ticketType);
        await _dbContext.SaveChangesAsync();

        return ticketType;
    }

    private async Task<Order> CreateOrderAsync(
        TicketType ticketType,
        int quantity,
        DateTime createdAt,
        OrderStatus? status = null)
    {
        var order = new Order(_buyerId, _festival.Id, createdAt, TimeSpan.FromMinutes(10));
        order.AddItem(ticketType.Id, quantity, ticketType.Price);

        await _orderRepository.AddAsync(order);

        if (status is not null)
        {
            // Order has no Confirm/Cancel methods yet, so set the status directly.
            _dbContext.Entry(order).Property(o => o.Status).CurrentValue = status.Value;
            await _dbContext.SaveChangesAsync();
        }

        return order;
    }

    [Fact]
    public async Task GetReservedQuantity_WithoutOrders_ReturnsZero()
    {
        var ticketType = await CreateTicketTypeAsync();

        var reserved = await _orderRepository.GetReservedQuantityAsync(ticketType.Id, Now);

        reserved.Should().Be(0);
    }

    [Fact]
    public async Task GetReservedQuantity_CountsActiveReservation()
    {
        var ticketType = await CreateTicketTypeAsync();
        await CreateOrderAsync(ticketType, 3, Now.AddMinutes(-5));

        var reserved = await _orderRepository.GetReservedQuantityAsync(ticketType.Id, Now);

        reserved.Should().Be(3);
    }

    [Fact]
    public async Task GetReservedQuantity_DoesNotCountExpiredReservation()
    {
        var ticketType = await CreateTicketTypeAsync();
        await CreateOrderAsync(ticketType, 3, Now.AddMinutes(-20));

        var reserved = await _orderRepository.GetReservedQuantityAsync(ticketType.Id, Now);

        reserved.Should().Be(0);
    }

    [Fact]
    public async Task GetReservedQuantity_DoesNotCountReservationExpiringExactlyNow()
    {
        var ticketType = await CreateTicketTypeAsync();
        await CreateOrderAsync(ticketType, 3, Now.AddMinutes(-10));

        var reserved = await _orderRepository.GetReservedQuantityAsync(ticketType.Id, Now);

        reserved.Should().Be(0);
    }

    [Fact]
    public async Task GetReservedQuantity_CountsConfirmedOrderEvenWhenReservationTimePassed()
    {
        var ticketType = await CreateTicketTypeAsync();
        await CreateOrderAsync(ticketType, 4, Now.AddHours(-3), OrderStatus.Confirmed);

        var reserved = await _orderRepository.GetReservedQuantityAsync(ticketType.Id, Now);

        reserved.Should().Be(4);
    }

    [Fact]
    public async Task GetReservedQuantity_DoesNotCountCancelledOrder()
    {
        var ticketType = await CreateTicketTypeAsync();
        await CreateOrderAsync(ticketType, 5, Now.AddMinutes(-1), OrderStatus.Cancelled);

        var reserved = await _orderRepository.GetReservedQuantityAsync(ticketType.Id, Now);

        reserved.Should().Be(0);
    }

    [Fact]
    public async Task GetReservedQuantity_SumsSeveralOrdersOfTheSameTicketType()
    {
        var ticketType = await CreateTicketTypeAsync();
        await CreateOrderAsync(ticketType, 2, Now.AddMinutes(-1));
        await CreateOrderAsync(ticketType, 3, Now.AddMinutes(-2));
        await CreateOrderAsync(ticketType, 4, Now.AddHours(-1), OrderStatus.Confirmed);
        await CreateOrderAsync(ticketType, 10, Now.AddHours(-2));

        var reserved = await _orderRepository.GetReservedQuantityAsync(ticketType.Id, Now);

        reserved.Should().Be(9);
    }

    [Fact]
    public async Task GetReservedQuantity_DoesNotMixDifferentTicketTypes()
    {
        var vip = await CreateTicketTypeAsync("VIP");
        var standard = await CreateTicketTypeAsync("Standard");
        await CreateOrderAsync(vip, 2, Now.AddMinutes(-1));
        await CreateOrderAsync(standard, 7, Now.AddMinutes(-1));

        var reservedVip = await _orderRepository.GetReservedQuantityAsync(vip.Id, Now);
        var reservedStandard = await _orderRepository.GetReservedQuantityAsync(standard.Id, Now);

        reservedVip.Should().Be(2);
        reservedStandard.Should().Be(7);
    }

    [Fact]
    public async Task GetByIds_ReturnsOnlyRequestedTicketTypes()
    {
        var vip = await CreateTicketTypeAsync("VIP");
        var standard = await CreateTicketTypeAsync("Standard");
        await CreateTicketTypeAsync("Early Bird");

        var result = await _ticketTypeRepository.GetByIdsAsync([vip.Id, standard.Id]);

        result.Select(t => t.Id).Should().BeEquivalentTo([vip.Id, standard.Id]);
    }

    [Fact]
    public async Task GetByIds_WithUnknownId_ReturnsOnlyExistingOnes()
    {
        var vip = await CreateTicketTypeAsync("VIP");

        var result = await _ticketTypeRepository.GetByIdsAsync([vip.Id, Guid.NewGuid()]);

        result.Should().ContainSingle().Which.Id.Should().Be(vip.Id);
    }
}
