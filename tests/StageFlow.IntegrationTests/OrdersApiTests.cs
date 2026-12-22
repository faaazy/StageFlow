using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class OrdersApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record LoginResponse(string AccessToken);

    private record IdResponse(Guid Id);

    private record OrderItemResponseDto(Guid Id, Guid TicketTypeId, int Quantity, decimal UnitPrice);

    private record OrderResponseDto(
        Guid Id,
        Guid FestivalId,
        string Status,
        DateTime CreatedAt,
        DateTime ExpiresAt,
        decimal TotalPrice,
        List<OrderItemResponseDto> Items);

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

    private async Task<Guid> CreateFestivalAsync(string organizerToken, params string[] statuses)
    {
        var response = await _client.SendAsync(Request(HttpMethod.Post, "/festivals", new
        {
            Name = "Test Fest",
            Location = "Moscow",
            StartDate = DateTime.UtcNow.AddDays(30),
            EndDate = DateTime.UtcNow.AddDays(32),
            TimeZone = "Europe/Moscow"
        }, organizerToken));

        var festival = await response.Content.ReadFromJsonAsync<IdResponse>();

        foreach (var status in statuses)
        {
            var statusResponse = await _client.SendAsync(Request(
                HttpMethod.Post, $"/festivals/{festival!.Id}/status", new { Status = status }, organizerToken));

            statusResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        return festival!.Id;
    }

    private Task<Guid> CreateOnSaleFestivalAsync(string organizerToken) =>
        CreateFestivalAsync(organizerToken, "Published", "OnSale");

    private async Task<Guid> CreateTicketTypeAsync(
        Guid festivalId, string organizerToken, string name, decimal price, int totalQuantity)
    {
        var response = await _client.SendAsync(Request(
            HttpMethod.Post,
            $"/festivals/{festivalId}/ticket-types",
            new { Name = name, Price = price, TotalQuantity = totalQuantity },
            organizerToken));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var ticketType = await response.Content.ReadFromJsonAsync<IdResponse>();

        return ticketType!.Id;
    }

    private Task<HttpResponseMessage> CreateOrderAsync(
        Guid festivalId, string? token, params (Guid TicketTypeId, int Quantity)[] items) =>
        _client.SendAsync(Request(
            HttpMethod.Post,
            $"/festivals/{festivalId}/orders",
            new { Items = items.Select(i => new { i.TicketTypeId, i.Quantity }).ToList() },
            token));

    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized()
    {
        var response = await CreateOrderAsync(Guid.NewGuid(), token: null, (Guid.NewGuid(), 1));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Create_ByAnotherUserThanOrganizer_ReturnsReservedOrderWithTotalPrice()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var buyerToken = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(organizerToken);
        var vip = await CreateTicketTypeAsync(festivalId, organizerToken, "VIP", 49.90m, 10);
        var standard = await CreateTicketTypeAsync(festivalId, organizerToken, "Standard", 20m, 10);

        var response = await CreateOrderAsync(festivalId, buyerToken, (vip, 2), (standard, 1));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var order = await response.Content.ReadFromJsonAsync<OrderResponseDto>();

        order.Should().NotBeNull();
        order.Id.Should().NotBe(Guid.Empty);
        order.FestivalId.Should().Be(festivalId);
        order.Status.Should().Be("Reserved");
        order.ExpiresAt.Should().Be(order.CreatedAt.AddMinutes(10));
        order.TotalPrice.Should().Be(119.80m);
        order.Items.Should().HaveCount(2);
        order.Items.Single(i => i.TicketTypeId == vip).UnitPrice.Should().Be(49.90m);
        order.Items.Single(i => i.TicketTypeId == vip).Quantity.Should().Be(2);
    }

    [Fact]
    public async Task Create_ForNotExistingFestival_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();

        var response = await CreateOrderAsync(Guid.NewGuid(), token, (Guid.NewGuid(), 1));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_WithUnknownTicketType_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);

        var response = await CreateOrderAsync(festivalId, token, (Guid.NewGuid(), 1));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_WithTicketTypeOfAnotherFestival_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var otherFestivalId = await CreateOnSaleFestivalAsync(token);
        var foreignTicketType = await CreateTicketTypeAsync(otherFestivalId, token, "VIP", 10m, 10);

        var response = await CreateOrderAsync(festivalId, token, (foreignTicketType, 1));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_ForFestivalNotOnSale_ReturnsConflict()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token, "Published");
        var ticketType = await CreateTicketTypeAsync(festivalId, token, "VIP", 10m, 10);

        var response = await CreateOrderAsync(festivalId, token, (ticketType, 1));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_WhenNotEnoughTickets_ReturnsConflict()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var ticketType = await CreateTicketTypeAsync(festivalId, token, "VIP", 10m, 2);

        var response = await CreateOrderAsync(festivalId, token, (ticketType, 3));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_WhenPreviousOrderReservedAllTickets_ReturnsConflict()
    {
        var organizerToken = await RegisterAndLoginAsync();
        var firstBuyerToken = await RegisterAndLoginAsync();
        var secondBuyerToken = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(organizerToken);
        var ticketType = await CreateTicketTypeAsync(festivalId, organizerToken, "VIP", 10m, 3);

        var first = await CreateOrderAsync(festivalId, firstBuyerToken, (ticketType, 3));
        var second = await CreateOrderAsync(festivalId, secondBuyerToken, (ticketType, 1));

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_WithoutItems_ReturnsBadRequest()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);

        var response = await CreateOrderAsync(festivalId, token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithMoreThanTenTickets_ReturnsBadRequest()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var ticketType = await CreateTicketTypeAsync(festivalId, token, "VIP", 10m, 100);

        var response = await CreateOrderAsync(festivalId, token, (ticketType, 11));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_WithInvalidQuantity_ReturnsBadRequest(int quantity)
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var ticketType = await CreateTicketTypeAsync(festivalId, token, "VIP", 10m, 100);

        var response = await CreateOrderAsync(festivalId, token, (ticketType, quantity));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithSameTicketTypeTwice_ReturnsBadRequest()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateOnSaleFestivalAsync(token);
        var ticketType = await CreateTicketTypeAsync(festivalId, token, "VIP", 10m, 100);

        var response = await CreateOrderAsync(festivalId, token, (ticketType, 1), (ticketType, 2));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
