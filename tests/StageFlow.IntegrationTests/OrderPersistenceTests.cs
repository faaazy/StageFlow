using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StageFlow.Domain.Festival;
using StageFlow.Domain.Orders;
using StageFlow.Infrastructure.Persistence;
using StageFlow.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

namespace StageFlow.IntegrationTests;

public class OrderPersistenceTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("stageflow_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private AppDbContext _dbContext = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        optionsBuilder.UseNpgsql(_postgres.GetConnectionString());

        _dbContext = new AppDbContext(optionsBuilder.Options);

        await _dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private async Task<(Festival Festival, TicketType TicketType, Order Order)>
        CreateOrderWithItemAsync()
    {
        var organizerId = await TestData.CreateUserAsync(_dbContext);
        var buyerId = await TestData.CreateUserAsync(_dbContext);

        var festival = new Festival
        {
            Id = Guid.NewGuid(),
            OrganizerId = organizerId,
            Name = "Test Festival",
            Location = "Tallinn",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(2),
            TimeZone = "Europe/Tallinn"
        };

        _dbContext.Festivals.Add(festival);
        await _dbContext.SaveChangesAsync();

        var ticketType = new TicketType("VIP", 99.90m, 100, festival.Id);

        _dbContext.TicketTypes.Add(ticketType);
        await _dbContext.SaveChangesAsync();

        var order = new Order(buyerId, festival.Id, DateTime.UtcNow, TimeSpan.FromMinutes(10));
        order.AddItem(ticketType.Id, 2, ticketType.Price);

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();

        return (festival, ticketType, order);
    }

    [Fact]
    public async Task Should_save_and_load_order_with_items()
    {
        var (festival, ticketType, order) = await CreateOrderWithItemAsync();

        var loaded = await _dbContext.Orders
            .Include(o => o.Items)
            .SingleAsync(o => o.Id == order.Id);

        loaded.UserId.Should().Be(order.UserId);
        loaded.FestivalId.Should().Be(festival.Id);
        loaded.Status.Should().Be(OrderStatus.Reserved);

        var item = loaded.Items.Should().ContainSingle().Subject;
        item.TicketTypeId.Should().Be(ticketType.Id);
        item.Quantity.Should().Be(2);
        item.UnitPrice.Should().Be(99.90m);
    }

    [Fact]
    public async Task Should_not_delete_festival_that_has_orders()
    {
        var (festival, _, _) = await CreateOrderWithItemAsync();

        _dbContext.Festivals.Remove(
            await _dbContext.Festivals.SingleAsync(f => f.Id == festival.Id));
        var act = async () => await _dbContext.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Should_not_delete_ticket_type_that_is_used_in_an_order()
    {
        var (_, ticketType, _) = await CreateOrderWithItemAsync();

        _dbContext.TicketTypes.Remove(
            await _dbContext.TicketTypes.SingleAsync(t => t.Id == ticketType.Id));
        var act = async () => await _dbContext.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Should_delete_order_items_when_order_is_deleted()
    {
        var (_, _, order) = await CreateOrderWithItemAsync();

        _dbContext.Orders.Remove(
            await _dbContext.Orders.SingleAsync(o => o.Id == order.Id));
        await _dbContext.SaveChangesAsync();

        var remaining = await _dbContext.OrderItems.CountAsync(i => i.OrderId == order.Id);

        remaining.Should().Be(0);
    }
}
