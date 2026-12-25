using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class OrderActionsApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record LoginResponse(string AccessToken);

    private record IdResponse(Guid Id);

    private record OrderResponseDto(Guid Id, Guid FestivalId, string Status, decimal TotalPrice);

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

    // Creates an on-sale festival with one ticket type and returns (festivalId, ticketTypeId).
    private async Task<(Guid FestivalId, Guid TicketTypeId)> CreateFestivalOnSaleAsync(
        string organizerToken, int totalQuantity)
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
            new { Name = "VIP", Price = 10m, TotalQuantity = totalQuantity },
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

    private Task<HttpResponseMessage> ConfirmAsync(Guid orderId, string? token) =>
        _client.SendAsync(Request(HttpMethod.Post, $"/orders/{orderId}/confirm", null, token));

    private Task<HttpResponseMessage> CancelAsync(Guid orderId, string? token) =>
        _client.SendAsync(Request(HttpMethod.Post, $"/orders/{orderId}/cancel", null, token));

    [Fact]
    public async Task Confirm_WithoutToken_ReturnsUnauthorized()
    {
        var response = await ConfirmAsync(Guid.NewGuid(), token: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Confirm_ByOwner_ReturnsConfirmedOrder()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken, 5);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 2, buyerToken);

        var response = await ConfirmAsync(orderId, buyerToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var order = await response.Content.ReadFromJsonAsync<OrderResponseDto>();

        order!.Id.Should().Be(orderId);
        order.Status.Should().Be("Confirmed");
        order.TotalPrice.Should().Be(20m);
    }

    [Fact]
    public async Task Confirm_ByAnotherUser_ReturnsNotFound()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var strangerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken, 5);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);

        var response = await ConfirmAsync(orderId, strangerToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Confirm_NotExistingOrder_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();

        var response = await ConfirmAsync(Guid.NewGuid(), token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Confirm_Twice_ReturnsConflict()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken, 5);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);
        await ConfirmAsync(orderId, buyerToken);

        var response = await ConfirmAsync(orderId, buyerToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancel_WithoutToken_ReturnsUnauthorized()
    {
        var response = await CancelAsync(Guid.NewGuid(), token: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cancel_ByOwner_ReturnsCancelledOrderAndFreesTickets()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var otherBuyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken, 2);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 2, buyerToken);

        var response = await CancelAsync(orderId, buyerToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var order = await response.Content.ReadFromJsonAsync<OrderResponseDto>();

        order!.Status.Should().Be("Cancelled");

        // The two tickets must be available for another buyer again.
        await CreateOrderAsync(festivalId, ticketTypeId, 2, otherBuyerToken);
    }

    [Fact]
    public async Task Cancel_ByAnotherUser_ReturnsNotFound()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var strangerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken, 5);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);

        var response = await CancelAsync(orderId, strangerToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cancel_ConfirmedOrder_ReturnsConflict()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken, 5);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);
        await ConfirmAsync(orderId, buyerToken);

        var response = await CancelAsync(orderId, buyerToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancel_Twice_ReturnsConflict()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var (festivalId, ticketTypeId) = await CreateFestivalOnSaleAsync(organizerToken, 5);
        var orderId = await CreateOrderAsync(festivalId, ticketTypeId, 1, buyerToken);
        await CancelAsync(orderId, buyerToken);

        var response = await CancelAsync(orderId, buyerToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
