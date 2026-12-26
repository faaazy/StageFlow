using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class OrderQueryApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record LoginResponse(string AccessToken);

    private record IdResponse(Guid Id);

    private record OrderItemDto(Guid TicketTypeId, int Quantity, decimal UnitPrice);

    private record OrderResponseDto(
        Guid Id, Guid FestivalId, string Status, decimal TotalPrice, List<OrderItemDto> Items);

    private async Task<string> RegisterAndLoginAsync()
    {
        var email = $"test-{Guid.NewGuid():N}@example.com";
        var password = "StrongPass123!";

        await _client.PostAsJsonAsync(
            "/auth/register", new { Email = email, Password = password });

        var loginResponse = await _client.PostAsJsonAsync(
            "/auth/login", new { Email = email, Password = password });
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        return login!.AccessToken;
    }

    private static HttpRequestMessage Request(
        HttpMethod method, string url, object? body, string? token)
    {
        var request = new HttpRequestMessage(method, url);

        if (body is not null)
            request.Content = JsonContent.Create(body);

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    private async Task<(Guid FestivalId, Guid TicketTypeId)> CreateFestivalOnSaleAsync(
        string organizerToken)
    {
        var festivalResponse = await _client.SendAsync(Request(HttpMethod.Post, "/festivals", new
        {
            Name = "Test Fest",
            Location = "Moscow",
            StartDate = DateTime.UtcNow.AddDays(30),
            EndDate = DateTime.UtcNow.AddDays(32),
            TimeZone = "Europe/Moscow"
        }, organizerToken));
        var festival = await festivalResponse.Content.ReadFromJsonAsync<IdResponse>();

        foreach (var status in new[] { "Published", "OnSale" })
        {
            var statusResponse = await _client.SendAsync(Request(
                HttpMethod.Post, $"/festivals/{festival!.Id}/status", new { Status = status }, organizerToken));

            statusResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var ticketTypeResponse = await _client.SendAsync(Request(
            HttpMethod.Post,
            $"/festivals/{festival!.Id}/ticket-types",
            new { Name = "VIP", Price = 10m, TotalQuantity = 100 },
            organizerToken));
        var ticketType = await ticketTypeResponse.Content.ReadFromJsonAsync<IdResponse>();

        return (festival.Id, ticketType!.Id);
    }

    private async Task<Guid> CreateOrderAsync(
        Guid festivalId, Guid ticketTypeId, int quantity, string buyerToken)
    {
        var response = await _client.SendAsync(Request(
            HttpMethod.Post,
            $"/festivals/{festivalId}/orders",
            new { Items = new[] { new { TicketTypeId = ticketTypeId, Quantity = quantity } } },
            buyerToken));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var order = await response.Content.ReadFromJsonAsync<IdResponse>();

        return order!.Id;
    }

    private Task<HttpResponseMessage> GetOrderAsync(Guid orderId, string? token) =>
        _client.SendAsync(Request(HttpMethod.Get, $"/orders/{orderId}", null, token));

    private Task<HttpResponseMessage> GetMineAsync(string? token) =>
        _client.SendAsync(Request(HttpMethod.Get, "/orders/mine", null, token));

    [Fact]
    public async Task GetById_WithoutToken_ReturnsUnauthorized()
    {
        var response = await GetOrderAsync(Guid.NewGuid(), token: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetById_ByOwner_ReturnsOrderWithItems()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 3, buyerToken);

        var response = await GetOrderAsync(orderId, buyerToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var order = await response.Content.ReadFromJsonAsync<OrderResponseDto>();

        order!.Id.Should().Be(orderId);
        order.FestivalId.Should().Be(festivalId);
        order.Status.Should().Be("Reserved");
        order.TotalPrice.Should().Be(30m);
        order.Items.Should().ContainSingle().Which.Quantity.Should().Be(3);
    }

    [Fact]
    public async Task GetById_ByAnotherUser_ReturnsNotFound()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var strangerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);

        var response = await GetOrderAsync(orderId, strangerToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetById_NotExistingOrder_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();

        var response = await GetOrderAsync(Guid.NewGuid(), token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetMine_WithoutToken_ReturnsUnauthorized()
    {
        var response = await GetMineAsync(token: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMine_WithoutOrders_ReturnsEmptyList()
    {
        var token = await RegisterAndLoginAsync();

        var response = await GetMineAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var orders = await response.Content.ReadFromJsonAsync<List<OrderResponseDto>>();

        orders.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyOwnOrdersNewestFirst()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var otherBuyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken);
        var firstOrderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);
        await CreateOrderAsync(festivalId, ticketTypeId, 1, otherBuyerToken);
        var secondOrderId = await CreateOrderAsync(festivalId, ticketTypeId, 2, buyerToken);

        var response = await GetMineAsync(buyerToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var orders = await response.Content.ReadFromJsonAsync<List<OrderResponseDto>>();

        orders!.Select(o => o.Id).Should().Equal(secondOrderId, firstOrderId);
        orders.All(o => o.Items.Count == 1).Should().BeTrue();
    }

    [Fact]
    public async Task GetMine_ShowsUpdatedStatusAfterCancel()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);
        await _client.SendAsync(Request(HttpMethod.Post, $"/orders/{orderId}/cancel", null, buyerToken));

        var response = await GetMineAsync(buyerToken);

        var orders = await response.Content.ReadFromJsonAsync<List<OrderResponseDto>>();

        orders.Should().ContainSingle().Which.Status.Should().Be("Cancelled");
    }
}
