using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StageFlow.Application.Orders;
using StageFlow.Application.Orders.Exceptions;
using StageFlow.Domain.Festival;
using StageFlow.Domain.Orders;
using StageFlow.Infrastructure.Festivals;
using StageFlow.Infrastructure.Orders;
using StageFlow.Infrastructure.Persistence;
using StageFlow.Infrastructure.TicketTypes;
using StageFlow.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

namespace StageFlow.IntegrationTests;

public class OrderLifecycleServiceTests : IAsyncLifetime
{
    private static readonly DateTime Start = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private sealed class MutableTimeProvider(DateTime utcNow) : TimeProvider
    {
        public DateTime UtcNow { get; set; } = utcNow;

        public override DateTimeOffset GetUtcNow() => new(UtcNow, TimeSpan.Zero);
    }

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("stageflow_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly MutableTimeProvider _time = new(Start);

    private DbContextOptions<AppDbContext> _options = null!;
    private Festival _festival = null!;
    private TicketType _ticketType = null!;
    private Guid _buyerId;
    private Guid _otherBuyerId;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var dbContext = new AppDbContext(_options);

        await dbContext.Database.MigrateAsync();

        var organizerId = await TestData.CreateUserAsync(dbContext);
        _buyerId = await TestData.CreateUserAsync(dbContext);
        _otherBuyerId = await TestData.CreateUserAsync(dbContext);

        _festival = new Festival
        {
            Id = Guid.NewGuid(),
            OrganizerId = organizerId,
            Name = "Test Festival",
            Location = "Tallinn",
            StartDate = Start.AddDays(30),
            EndDate = Start.AddDays(32),
            TimeZone = "Europe/Tallinn"
        };
        _festival.ChangeStatus(FestivalStatus.Published);
        _festival.ChangeStatus(FestivalStatus.OnSale);

        dbContext.Festivals.Add(_festival);
        await dbContext.SaveChangesAsync();

        _ticketType = new TicketType("VIP", 50m, 3, _festival.Id);

        dbContext.TicketTypes.Add(_ticketType);
        await dbContext.SaveChangesAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    // Every call gets its own DbContext, like separate HTTP requests do.
    private async Task<Order> CreateOrderAsync(Guid userId, int quantity)
    {
        await using var dbContext = new AppDbContext(_options);

        var service = new CreateOrderService(
            new FestivalRepository(dbContext),
            new TicketTypeRepository(dbContext),
            new OrderRepository(dbContext),
            _time,
            new EfTransactionRunner(dbContext));

        return await service.CreateAsync(
            _festival.Id, userId, [new OrderItemRequest(_ticketType.Id, quantity)]);
    }

    private async Task<Order> ConfirmAsync(Guid orderId, Guid userId)
    {
        await using var dbContext = new AppDbContext(_options);

        return await new ConfirmOrderService(new OrderRepository(dbContext), _time)
            .ConfirmAsync(orderId, userId);
    }

    private async Task<Order> CancelAsync(Guid orderId, Guid userId)
    {
        await using var dbContext = new AppDbContext(_options);

        return await new CancelOrderService(new OrderRepository(dbContext))
            .CancelAsync(orderId, userId);
    }

    private async Task<OrderStatus> GetStatusAsync(Guid orderId)
    {
        await using var dbContext = new AppDbContext(_options);

        return (await dbContext.Orders.SingleAsync(o => o.Id == orderId)).Status;
    }

    [Fact]
    public async Task Confirm_ByOwnerBeforeExpiration_SavesConfirmedStatus()
    {
        var order = await CreateOrderAsync(_buyerId, 1);
        _time.UtcNow = Start.AddMinutes(5);

        var confirmed = await ConfirmAsync(order.Id, _buyerId);

        confirmed.Status.Should().Be(OrderStatus.Confirmed);
        (await GetStatusAsync(order.Id)).Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public async Task Confirm_ByAnotherUser_ThrowsNotFoundAndKeepsStatus()
    {
        var order = await CreateOrderAsync(_buyerId, 1);

        var act = () => ConfirmAsync(order.Id, _otherBuyerId);

        await act.Should().ThrowAsync<OrderNotFoundException>();
        (await GetStatusAsync(order.Id)).Should().Be(OrderStatus.Reserved);
    }

    [Fact]
    public async Task Confirm_NotExistingOrder_ThrowsNotFound()
    {
        var act = () => ConfirmAsync(Guid.NewGuid(), _buyerId);

        await act.Should().ThrowAsync<OrderNotFoundException>();
    }

    [Fact]
    public async Task Confirm_AfterReservationExpired_ThrowsStateExceptionAndKeepsStatus()
    {
        var order = await CreateOrderAsync(_buyerId, 1);
        _time.UtcNow = Start.AddMinutes(10);

        var act = () => ConfirmAsync(order.Id, _buyerId);

        await act.Should().ThrowAsync<OrderStateException>();
        (await GetStatusAsync(order.Id)).Should().Be(OrderStatus.Reserved);
    }

    [Fact]
    public async Task Confirm_Twice_ThrowsStateException()
    {
        var order = await CreateOrderAsync(_buyerId, 1);
        await ConfirmAsync(order.Id, _buyerId);

        var act = () => ConfirmAsync(order.Id, _buyerId);

        await act.Should().ThrowAsync<OrderStateException>();
    }

    [Fact]
    public async Task Confirm_CancelledOrder_ThrowsStateException()
    {
        var order = await CreateOrderAsync(_buyerId, 1);
        await CancelAsync(order.Id, _buyerId);

        var act = () => ConfirmAsync(order.Id, _buyerId);

        await act.Should().ThrowAsync<OrderStateException>();
    }

    [Fact]
    public async Task Cancel_ByOwner_SavesCancelledStatus()
    {
        var order = await CreateOrderAsync(_buyerId, 1);

        var cancelled = await CancelAsync(order.Id, _buyerId);

        cancelled.Status.Should().Be(OrderStatus.Cancelled);
        (await GetStatusAsync(order.Id)).Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public async Task Cancel_ByAnotherUser_ThrowsNotFoundAndKeepsStatus()
    {
        var order = await CreateOrderAsync(_buyerId, 1);

        var act = () => CancelAsync(order.Id, _otherBuyerId);

        await act.Should().ThrowAsync<OrderNotFoundException>();
        (await GetStatusAsync(order.Id)).Should().Be(OrderStatus.Reserved);
    }

    [Fact]
    public async Task Cancel_NotExistingOrder_ThrowsNotFound()
    {
        var act = () => CancelAsync(Guid.NewGuid(), _buyerId);

        await act.Should().ThrowAsync<OrderNotFoundException>();
    }

    [Fact]
    public async Task Cancel_ConfirmedOrder_ThrowsStateExceptionAndKeepsStatus()
    {
        var order = await CreateOrderAsync(_buyerId, 1);
        await ConfirmAsync(order.Id, _buyerId);

        var act = () => CancelAsync(order.Id, _buyerId);

        await act.Should().ThrowAsync<OrderStateException>();
        (await GetStatusAsync(order.Id)).Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public async Task Cancel_Twice_ThrowsStateException()
    {
        var order = await CreateOrderAsync(_buyerId, 1);
        await CancelAsync(order.Id, _buyerId);

        var act = () => CancelAsync(order.Id, _buyerId);

        await act.Should().ThrowAsync<OrderStateException>();
    }

    [Fact]
    public async Task AfterCancel_TicketsBecomeAvailableForAnotherBuyer()
    {
        var order = await CreateOrderAsync(_buyerId, 3);
        var blocked = () => CreateOrderAsync(_otherBuyerId, 1);
        await blocked.Should().ThrowAsync<NotEnoughTicketsException>();

        await CancelAsync(order.Id, _buyerId);

        var newOrder = await CreateOrderAsync(_otherBuyerId, 3);
        newOrder.Items.Should().ContainSingle().Which.Quantity.Should().Be(3);
    }

    [Fact]
    public async Task AfterReservationExpires_TicketsBecomeAvailableForAnotherBuyer()
    {
        await CreateOrderAsync(_buyerId, 3);
        _time.UtcNow = Start.AddMinutes(11);

        var newOrder = await CreateOrderAsync(_otherBuyerId, 3);

        newOrder.Items.Should().ContainSingle().Which.Quantity.Should().Be(3);
    }

    [Fact]
    public async Task ConfirmedOrder_KeepsTicketsTakenAfterReservationTimeIsOver()
    {
        var order = await CreateOrderAsync(_buyerId, 3);
        _time.UtcNow = Start.AddMinutes(5);
        await ConfirmAsync(order.Id, _buyerId);
        _time.UtcNow = Start.AddHours(3);

        var act = () => CreateOrderAsync(_otherBuyerId, 1);

        await act.Should().ThrowAsync<NotEnoughTicketsException>();
    }
}
