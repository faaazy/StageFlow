using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class PublicFestivalDetailsApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record LoginResponse(string AccessToken);

    private record IdResponse(Guid Id);

    private record PublicFestivalDto(
        Guid Id, string Name, string? Description, string Location,
        DateTime StartDate, DateTime EndDate, string TimeZone);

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

    private async Task<Guid> CreateFestivalAsync(string token, params string[] statuses)
    {
        var response = await _client.SendAsync(Request(HttpMethod.Post, "/festivals", new
        {
            Name = "Details Fest",
            Description = "Great festival",
            Location = "Tallinn",
            StartDate = DateTime.UtcNow.AddDays(30),
            EndDate = DateTime.UtcNow.AddDays(32),
            TimeZone = "Europe/Tallinn"
        }, token));
        var festival = await response.Content.ReadFromJsonAsync<IdResponse>();

        foreach (var status in statuses)
        {
            var statusResponse = await _client.SendAsync(Request(
                HttpMethod.Post, $"/festivals/{festival!.Id}/status", new { Status = status }, token));

            statusResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        return festival!.Id;
    }

    [Fact]
    public async Task GetPublicById_OnSaleFestival_ReturnsDetailsWithoutToken()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token, "Published", "OnSale");

        var response = await _client.GetAsync($"/festivals/public/{festivalId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var festival = await response.Content.ReadFromJsonAsync<PublicFestivalDto>();

        festival!.Id.Should().Be(festivalId);
        festival.Name.Should().Be("Details Fest");
        festival.Description.Should().Be("Great festival");
        festival.Location.Should().Be("Tallinn");
        festival.TimeZone.Should().Be("Europe/Tallinn");
    }

    [Fact]
    public async Task GetPublicById_DoesNotExposeOrganizerIdOrStatus()
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = await CreateFestivalAsync(token, "Published", "OnSale");

        var response = await _client.GetAsync($"/festivals/public/{festivalId}");
        var json = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(json);

        document.RootElement.TryGetProperty("organizerId", out _).Should().BeFalse();
        document.RootElement.TryGetProperty("status", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetPublicById_FestivalNotOnSale_ReturnsNotFound(bool published)
    {
        var token = await RegisterAndLoginAsync();
        var festivalId = published
            ? await CreateFestivalAsync(token, "Published")
            : await CreateFestivalAsync(token);

        var response = await _client.GetAsync($"/festivals/public/{festivalId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetPublicById_NotExistingFestival_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/festivals/public/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
