using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Application.Orders;
using StageFlow.Application.Orders.Exceptions;
using StageFlow.Application.TicketTypes.Exceptions;
using StageFlow.Domain.Festival;
using StageFlow.Domain.Orders;
using StageFlow.Infrastructure.Festivals;
using StageFlow.Infrastructure.Orders;
using StageFlow.Infrastructure.Persistence;
using StageFlow.Infrastructure.TicketTypes;
using StageFlow.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

namespace StageFlow.IntegrationTests;

public class CreateOrderServiceTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("stageflow_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private DbContextOptions<AppDbContext> _options = null!;
    private AppDbContext _dbContext = null!;
    private CreateOrderService _service = null!;
    private Guid _organizerId;
    private Guid _buyerId;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _dbContext = new AppDbContext(_options);

        await _dbContext.Database.MigrateAsync();

        _service = CreateService(_dbContext);

        _organizerId = await TestData.CreateUserAsync(_dbContext);
        _buyerId = await TestData.CreateUserAsync(_dbContext);
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private static CreateOrderService CreateService(AppDbContext dbContext) =>
        new(
            new FestivalRepository(dbContext),
            new TicketTypeRepository(dbContext),
            new OrderRepository(dbContext),
            new FixedTimeProvider(Now),
            new EfTransactionRunner(dbContext));

    private async Task<Festival> CreateFestivalAsync(FestivalStatus status = FestivalStatus.OnSale)
    {
        var festival = new Festival
        {
            Id = Guid.NewGuid(),
            OrganizerId = _organizerId,
            Name = "Test Festival",
            Location = "Tallinn",
            StartDate = Now.AddDays(30),
            EndDate = Now.AddDays(32),
            TimeZone = "Europe/Tallinn"
        };

        if (status is FestivalStatus.Published or FestivalStatus.OnSale)
            festival.ChangeStatus(FestivalStatus.Published);

        if (status == FestivalStatus.OnSale)
            festival.ChangeStatus(FestivalStatus.OnSale);

        _dbContext.Festivals.Add(festival);
        await _dbContext.SaveChangesAsync();

        return festival;
    }

    private async Task<TicketType> CreateTicketTypeAsync(
        Festival festival, int totalQuantity = 100, decimal price = 50m, string name = "VIP")
    {
        var ticketType = new TicketType(name, price, totalQuantity, festival.Id);

        _dbContext.TicketTypes.Add(ticketType);
        await _dbContext.SaveChangesAsync();

        return ticketType;
    }

    private async Task<Order> CreateExistingOrderAsync(
        Festival festival,
        TicketType ticketType,
        int quantity,
        DateTime createdAt,
        OrderStatus? status = null)
    {
        var order = new Order(_buyerId, festival.Id, createdAt, TimeSpan.FromMinutes(10));
        order.AddItem(ticketType.Id, quantity, ticketType.Price);

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();

        if (status is not null)
        {
            _dbContext.Entry(order).Property(o => o.Status).CurrentValue = status.Value;
            await _dbContext.SaveChangesAsync();
        }

        return order;
    }

    private static List<OrderItemRequest> Items(params (Guid TicketTypeId, int Quantity)[] items) =>
        items.Select(i => new OrderItemRequest(i.TicketTypeId, i.Quantity)).ToList();

    [Fact]
    public async Task Create_WithValidData_SavesReservedOrderWithPriceFromDatabase()
    {
        var festival = await CreateFestivalAsync();
        var vip = await CreateTicketTypeAsync(festival, price: 99.90m, name: "VIP");
        var standard = await CreateTicketTypeAsync(festival, price: 20m, name: "Standard");

        var order = await _service.CreateAsync(
            festival.Id, _buyerId, Items((vip.Id, 2), (standard.Id, 3)));

        _dbContext.ChangeTracker.Clear();
        var saved = await _dbContext.Orders.Include(o => o.Items).SingleAsync(o => o.Id == order.Id);

        saved.UserId.Should().Be(_buyerId);
        saved.FestivalId.Should().Be(festival.Id);
        saved.Status.Should().Be(OrderStatus.Reserved);
        saved.CreatedAt.Should().Be(Now);
        saved.ExpiresAt.Should().Be(Now.AddMinutes(10));
        saved.Items.Should().HaveCount(2);
        saved.Items.Single(i => i.TicketTypeId == vip.Id).UnitPrice.Should().Be(99.90m);
        saved.Items.Single(i => i.TicketTypeId == vip.Id).Quantity.Should().Be(2);
        saved.Items.Single(i => i.TicketTypeId == standard.Id).UnitPrice.Should().Be(20m);
    }

    [Fact]
    public async Task Create_ForNotExistingFestival_ThrowsFestivalNotFound()
    {
        var act = () => _service.CreateAsync(Guid.NewGuid(), _buyerId, Items((Guid.NewGuid(), 1)));

        await act.Should().ThrowAsync<FestivalNotFoundException>();
    }

    [Theory]
    [InlineData(FestivalStatus.Draft)]
    [InlineData(FestivalStatus.Published)]
    public async Task Create_ForFestivalNotOnSale_ThrowsFestivalNotOnSale(FestivalStatus status)
    {
        var festival = await CreateFestivalAsync(status);
        var ticketType = await CreateTicketTypeAsync(festival);

        var act = () => _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 1)));

        await act.Should().ThrowAsync<FestivalNotOnSaleException>();
    }

    [Fact]
    public async Task Create_WithoutItems_ThrowsOrderValidation()
    {
        var festival = await CreateFestivalAsync();

        var act = () => _service.CreateAsync(festival.Id, _buyerId, []);

        await act.Should().ThrowAsync<OrderValidationException>();
    }

    [Fact]
    public async Task Create_WithMoreThanTenTickets_ThrowsOrderValidation()
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival);

        var act = () => _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 11)));

        await act.Should().ThrowAsync<OrderValidationException>();
    }

    [Fact]
    public async Task Create_WithExactlyTenTickets_Succeeds()
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival);

        var order = await _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 10)));

        order.Items.Should().ContainSingle().Which.Quantity.Should().Be(10);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_WithInvalidQuantity_ThrowsOrderValidation(int quantity)
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival);

        var act = () => _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, quantity)));

        await act.Should().ThrowAsync<OrderValidationException>();
    }

    [Fact]
    public async Task Create_WithSameTicketTypeTwice_ThrowsOrderValidation()
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival);

        var act = () => _service.CreateAsync(
            festival.Id, _buyerId, Items((ticketType.Id, 1), (ticketType.Id, 2)));

        await act.Should().ThrowAsync<OrderValidationException>();
    }

    [Fact]
    public async Task Create_WithUnknownTicketType_ThrowsTicketTypeNotFound()
    {
        var festival = await CreateFestivalAsync();

        var act = () => _service.CreateAsync(festival.Id, _buyerId, Items((Guid.NewGuid(), 1)));

        await act.Should().ThrowAsync<TicketTypeNotFoundException>();
    }

    [Fact]
    public async Task Create_WithTicketTypeOfAnotherFestival_ThrowsTicketTypeNotFound()
    {
        var festival = await CreateFestivalAsync();
        var otherFestival = await CreateFestivalAsync();
        var foreignTicketType = await CreateTicketTypeAsync(otherFestival);

        var act = () => _service.CreateAsync(festival.Id, _buyerId, Items((foreignTicketType.Id, 1)));

        await act.Should().ThrowAsync<TicketTypeNotFoundException>();
    }

    [Fact]
    public async Task Create_WhenNotEnoughTicketsLeft_ThrowsAndDoesNotSaveOrder()
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival, totalQuantity: 5);
        await CreateExistingOrderAsync(festival, ticketType, 4, Now.AddMinutes(-1));

        var act = () => _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 2)));

        await act.Should().ThrowAsync<NotEnoughTicketsException>();
        (await _dbContext.Orders.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_ForExactlyTheRemainingTickets_Succeeds()
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival, totalQuantity: 5);
        await CreateExistingOrderAsync(festival, ticketType, 4, Now.AddMinutes(-1));

        var order = await _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 1)));

        order.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_AfterReservationExpired_TicketsAreAvailableAgain()
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival, totalQuantity: 5);
        await CreateExistingOrderAsync(festival, ticketType, 5, Now.AddMinutes(-20));

        var order = await _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 5)));

        order.Items.Should().ContainSingle().Which.Quantity.Should().Be(5);
    }

    [Fact]
    public async Task Create_WhenTicketsAreSoldInConfirmedOrder_ThrowsNotEnoughTickets()
    {
        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival, totalQuantity: 5);
        await CreateExistingOrderAsync(
            festival, ticketType, 5, Now.AddHours(-3), OrderStatus.Confirmed);

        var act = () => _service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 1)));

        await act.Should().ThrowAsync<NotEnoughTicketsException>();
    }

    // Race condition: many buyers try to take the last tickets at the same moment.
    // Without locking, several requests read the same "tickets left" value and all
    // of them succeed, so more tickets are sold than exist. This test is expected to FAIL
    // until the service locks the ticket type row inside a transaction.
    [Fact]
    public async Task Create_WithManyConcurrentRequests_NeverSellsMoreThanTotalQuantity()
    {
        const int totalQuantity = 5;
        const int concurrentRequests = 30;

        var festival = await CreateFestivalAsync();
        var ticketType = await CreateTicketTypeAsync(festival, totalQuantity);

        var start = new TaskCompletionSource();

        var tasks = Enumerable.Range(0, concurrentRequests).Select(_ => Task.Run(async () =>
        {
            await using var dbContext = new AppDbContext(_options);
            var service = CreateService(dbContext);

            await start.Task;

            try
            {
                await service.CreateAsync(festival.Id, _buyerId, Items((ticketType.Id, 1)));
                return true;
            }
            catch (NotEnoughTicketsException)
            {
                return false;
            }
        })).ToList();

        start.SetResult();
        var results = await Task.WhenAll(tasks);

        await using var checkContext = new AppDbContext(_options);
        var soldItems = await checkContext.OrderItems
            .Where(i => i.TicketTypeId == ticketType.Id)
            .SumAsync(i => i.Quantity);

        soldItems.Should().Be(totalQuantity);
        results.Count(success => success).Should().Be(totalQuantity);
    }
}
