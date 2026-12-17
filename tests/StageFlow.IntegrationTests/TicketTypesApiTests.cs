using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class TicketTypesApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record LoginResponse(string AccessToken);

    private record FestivalResponseDto(Guid Id);

    private record TicketTypeResponseDto(
        Guid Id, Guid FestivalId, string Name, decimal Price, int TotalQuantity);

    private async Task<string> RegisterAndLoginAsync()
    {
        var email = $"test-{Guid.NewGuid():N}@example.com";
        var password = "StrongPass123!";

        await _client.PostAsJsonAsync(
            "/auth/register", new { Email = email, Password = password });

        var loginResponse = await _client.PostAsJsonAsync(
            "/auth/login", new { Email = email, Password = password });
        var login = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        return login!.AccessToken;
    }

    private async Task<Guid> CreateFestivalAsync(string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/festivals")
        {
            Content = JsonContent.Create(new
            {
                Name = "Test Fest",
                Location = "Moscow",
                StartDate = DateTime.UtcNow.AddDays(30),
                EndDate = DateTime.UtcNow.AddDays(32),
                TimeZone = "Europe/Moscow"
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        var festival = await response.Content.ReadFromJsonAsync<FestivalResponseDto>();

        return festival!.Id;
    }

    private static HttpRequestMessage CreateTicketTypeRequest(
        Guid festivalId, object body, string? token)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post, $"/festivals/{festivalId}/ticket-types")
        {
            Content = JsonContent.Create(body)
        };

        if (token is not null)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    private static HttpRequestMessage GetTicketTypesRequest(Guid festivalId, string? token)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get, $"/festivals/{festivalId}/ticket-types");

        if (token is not null)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    private static object TicketTypeBody(
        string name = "VIP", decimal price = 49.90m, int totalQuantity = 100) =>
        new { Name = name, Price = price, TotalQuantity = totalQuantity };

    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.SendAsync(
            CreateTicketTypeRequest(Guid.NewGuid(), TicketTypeBody(), token: null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Create_ByOrganizer_ReturnsCreatedTicketType()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(festivalId, TicketTypeBody("VIP", 49.90m, 100), token));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var ticketType = await response.Content.ReadFromJsonAsync<TicketTypeResponseDto>();

        ticketType.Should().NotBeNull();
        ticketType.Id.Should().NotBe(Guid.Empty);
        ticketType.FestivalId.Should().Be(festivalId);
        ticketType.Name.Should().Be("VIP");
        ticketType.Price.Should().Be(49.90m);
        ticketType.TotalQuantity.Should().Be(100);
    }

    [Fact]
    public async Task Create_ByAnotherUser_ReturnsForbidden()
    {
        var ownerToken = await RegisterAndLoginAsync();
        var strangerToken = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(ownerToken);

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(festivalId, TicketTypeBody(), strangerToken));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_ForNotExistingFestival_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(Guid.NewGuid(), TicketTypeBody(), token));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_WithoutPrice_ReturnsBadRequest()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(festivalId, new { Name = "VIP", TotalQuantity = 10 }, token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("", 10, 10)]
    [InlineData("   ", 10, 10)]
    [InlineData("VIP", -1, 10)]
    [InlineData("VIP", 10, 0)]
    [InlineData("VIP", 10, -5)]
    public async Task Create_WithInvalidData_ReturnsBadRequest(
        string name, decimal price, int totalQuantity)
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(festivalId, TicketTypeBody(name, price, totalQuantity), token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithZeroPrice_ReturnsCreated()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(festivalId, TicketTypeBody("Free entry", 0m, 10), token));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("VIP")]
    [InlineData("  VIP  ")]
    public async Task Create_WithDuplicateName_ReturnsConflict(string secondName)
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);
        await _client.SendAsync(CreateTicketTypeRequest(festivalId, TicketTypeBody("VIP"), token));

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(festivalId, TicketTypeBody(secondName), token));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_WithSameNameInAnotherFestival_ReturnsCreated()
    {
        var token = await RegisterAndLoginAsync();
        var firstFestivalId = await CreateFestivalAsync(token);
        var secondFestivalId = await CreateFestivalAsync(token);
        await _client.SendAsync(
            CreateTicketTypeRequest(firstFestivalId, TicketTypeBody("VIP"), token));

        var response = await _client.SendAsync(
            CreateTicketTypeRequest(secondFestivalId, TicketTypeBody("VIP"), token));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task GetByFestival_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.SendAsync(
            GetTicketTypesRequest(Guid.NewGuid(), token: null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetByFestival_ForNotExistingFestival_ReturnsNotFound()
    {
        var token = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(GetTicketTypesRequest(Guid.NewGuid(), token));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetByFestival_ReturnsOnlyThisFestivalTicketTypesSortedByName()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);
        var otherFestivalId = await CreateFestivalAsync(token);
        await _client.SendAsync(CreateTicketTypeRequest(festivalId, TicketTypeBody("Standard"), token));
        await _client.SendAsync(CreateTicketTypeRequest(festivalId, TicketTypeBody("Early Bird"), token));
        await _client.SendAsync(CreateTicketTypeRequest(otherFestivalId, TicketTypeBody("Other"), token));

        var response = await _client.SendAsync(GetTicketTypesRequest(festivalId, token));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var ticketTypes = await response.Content.ReadFromJsonAsync<List<TicketTypeResponseDto>>();

        ticketTypes!.Select(t => t.Name).Should().Equal("Early Bird", "Standard");
    }

    [Fact]
    public async Task GetByFestival_WithoutTicketTypes_ReturnsEmptyList()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token);

        var response = await _client.SendAsync(GetTicketTypesRequest(festivalId, token));

        var ticketTypes = await response.Content.ReadFromJsonAsync<List<TicketTypeResponseDto>>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        ticketTypes.Should().BeEmpty();
    }
}
