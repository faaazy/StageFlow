using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StageFlow.Domain.Festival;
using StageFlow.Infrastructure.Persistence;
using StageFlow.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

namespace StageFlow.IntegrationTests;

public class TicketTypePersistenceTests : IAsyncLifetime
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

    private async Task<Festival> CreateFestivalAsync()
    {
        var organizerId = await TestData.CreateUserAsync(_dbContext);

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

        return festival;
    }

    [Fact]
    public async Task Should_save_and_load_ticket_type_with_exact_price()
    {
        var festival = await CreateFestivalAsync();

        _dbContext.TicketTypes.Add(new TicketType("VIP", 1234.56m, 100, festival.Id));
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();

        var loaded = await _dbContext.TicketTypes.SingleAsync(t => t.FestivalId == festival.Id);

        loaded.Name.Should().Be("VIP");
        loaded.Price.Should().Be(1234.56m);
        loaded.TotalQuantity.Should().Be(100);
    }

    [Fact]
    public async Task Should_reject_duplicate_ticket_type_name_in_same_festival()
    {
        var festival = await CreateFestivalAsync();

        _dbContext.TicketTypes.Add(new TicketType("VIP", 100m, 10, festival.Id));
        await _dbContext.SaveChangesAsync();

        _dbContext.TicketTypes.Add(new TicketType("VIP", 200m, 20, festival.Id));
        var act = async () => await _dbContext.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Should_allow_same_ticket_type_name_in_different_festivals()
    {
        var firstFestival = await CreateFestivalAsync();
        var secondFestival = await CreateFestivalAsync();

        _dbContext.TicketTypes.Add(new TicketType("VIP", 100m, 10, firstFestival.Id));
        _dbContext.TicketTypes.Add(new TicketType("VIP", 100m, 10, secondFestival.Id));

        var act = async () => await _dbContext.SaveChangesAsync();

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Should_delete_ticket_types_when_festival_is_deleted()
    {
        var festival = await CreateFestivalAsync();

        _dbContext.TicketTypes.Add(new TicketType("VIP", 100m, 10, festival.Id));
        await _dbContext.SaveChangesAsync();

        _dbContext.Festivals.Remove(festival);
        await _dbContext.SaveChangesAsync();

        var remaining = await _dbContext.TicketTypes.CountAsync(t => t.FestivalId == festival.Id);

        remaining.Should().Be(0);
    }
}
