using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using StageFlow.Domain.Orders;
using StageFlow.Infrastructure.Persistence;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class PublicTicketTypesApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record LoginResponse(string AccessToken);

    private record IdResponse(Guid Id);

    private record PublicTicketTypeDto(Guid Id, string Name, decimal Price, int Available);

    private async Task<string> RegisterAndLoginAsync()
    {
        var email = $"test-{Guid.NewGuid():N}@example.com";
        var password = "StrongPass123!";

        await _client.PostAsJsonAsync(
            "/auth/register", new { Email = email, Password = password });

        var response = await _client.PostAsJsonAsync(
            "/auth/login", new { Email = email, Password = password });
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();

        return login!.AccessToken;
    }

    private async Task<HttpResponseMessage> PostAsync(string url, object? body, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);

        if (body is not null)
            request.Content = JsonContent.Create(body);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        response.IsSuccessStatusCode.Should().BeTrue();

        return response;
    }

    private async Task<Guid> CreateIdAsync(string url, object body, string token)
    {
        var response = await PostAsync(url, body, token);
        var result = await response.Content.ReadFromJsonAsync<IdResponse>();

        return result!.Id;
    }

    private Task<Guid> CreateFestivalAsync(string token) =>
        CreateIdAsync("/festivals", new
        {
            Name = "Tickets Fest",
            Location = "Tallinn",
            StartDate = DateTime.UtcNow.AddDays(30),
            EndDate = DateTime.UtcNow.AddDays(32),
            TimeZone = "Europe/Tallinn"
        }, token);

    private async Task PutOnSaleAsync(Guid festivalId, string token)
    {
        foreach (var status in new[] { "Published", "OnSale" })
            await PostAsync($"/festivals/{festivalId}/status", new { Status = status }, token);
    }

    private async Task<Guid> CreateOnSaleFestivalAsync(string token)
    {
        var festivalId = await CreateFestivalAsync(token);
        await PutOnSaleAsync(festivalId, token);

        return festivalId;
    }

    private Task<Guid> CreateTicketTypeAsync(
        Guid festivalId, string name, int totalQuantity, string token) =>
        CreateIdAsync(
            $"/festivals/{festivalId}/ticket-types",
            new { Name = name, Price = 25.50m, TotalQuantity = totalQuantity },
            token);

    private Task<Guid> CreateOrderAsync(
        Guid festivalId, Guid ticketTypeId, int quantity, string token) =>
        CreateIdAsync(
            $"/festivals/{festivalId}/orders",
            new { Items = new[] { new { TicketTypeId = ticketTypeId, Quantity = quantity } } },
            token);

    private async Task<List<PublicTicketTypeDto>> GetTicketTypesAsync(Guid festivalId)
    {
        var response = await _client.GetAsync($"/festivals/public/{festivalId}/ticket-types");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return (await response.Content.ReadFromJsonAsync<List<PublicTicketTypeDto>>())!;
    }

    [Fact]
    public async Task Get_WithoutOrders_ReturnsFullQuantityWithoutToken()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var typeId = await CreateTicketTypeAsync(festivalId, "VIP", 100, token);

        var types = await GetTicketTypesAsync(festivalId);

        types.Should().ContainSingle()
            .Which.Should().Be(new PublicTicketTypeDto(typeId, "VIP", 25.50m, 100));
    }

    [Fact]
    public async Task Get_SubtractsReservedAndConfirmedPerType()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var vipId = await CreateTicketTypeAsync(festivalId, "VIP", 100, token);
        var standardId = await CreateTicketTypeAsync(festivalId, "Standard", 50, token);

        var confirmedId = await CreateOrderAsync(festivalId, vipId, 2, token);
        await PostAsync($"/orders/{confirmedId}/confirm", null, token);
        await CreateOrderAsync(festivalId, vipId, 1, token);
        await CreateOrderAsync(festivalId, standardId, 4, token);

        var types = await GetTicketTypesAsync(festivalId);

        types.Single(t => t.Id == vipId).Available.Should().Be(97);
        types.Single(t => t.Id == standardId).Available.Should().Be(46);
    }

    [Fact]
    public async Task Get_IgnoresCancelledOrders()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var typeId = await CreateTicketTypeAsync(festivalId, "VIP", 10, token);
        var orderId = await CreateOrderAsync(festivalId, typeId, 3, token);
        await PostAsync($"/orders/{orderId}/cancel", null, token);

        var types = await GetTicketTypesAsync(festivalId);

        types.Single().Available.Should().Be(10);
    }

    [Fact]
    public async Task Get_IgnoresExpiredReservations()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var typeId = await CreateTicketTypeAsync(festivalId, "VIP", 10, token);

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userId = await TestData.CreateUserAsync(dbContext);
            var order = new Order(
                userId, festivalId, DateTime.UtcNow.AddHours(-1), TimeSpan.FromMinutes(10));
            order.AddItem(typeId, 3, 25.50m);
            dbContext.Orders.Add(order);
            await dbContext.SaveChangesAsync();
        }

        var types = await GetTicketTypesAsync(festivalId);

        types.Single().Available.Should().Be(10);
    }

    [Fact]
    public async Task Get_DoesNotExposeTotalQuantity()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        await CreateTicketTypeAsync(festivalId, "VIP", 10, token);

        var json = await _client.GetStringAsync($"/festivals/public/{festivalId}/ticket-types");

        using var document = JsonDocument.Parse(json);

        document.RootElement[0].TryGetProperty("totalQuantity", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Get_FestivalNotOnSale_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);

        var response = await _client.GetAsync($"/festivals/public/{festivalId}/ticket-types");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_NotExistingFestival_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/festivals/public/{Guid.NewGuid()}/ticket-types");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
