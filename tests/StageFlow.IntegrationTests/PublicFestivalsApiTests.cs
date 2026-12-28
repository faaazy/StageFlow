using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class PublicFestivalsApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record LoginResponse(string AccessToken);

    private record IdResponse(Guid Id);

    private record PublicFestivalDto(
        Guid Id, string Name, string Location, DateTime StartDate, DateTime EndDate, string TimeZone);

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

    private async Task<(Guid Id, string Name)> CreateFestivalAsync(
        string token, int startInDays, params string[] statuses)
    {
        var name = $"Public {Guid.NewGuid():N}";

        var response = await _client.SendAsync(Request(HttpMethod.Post, "/festivals", new
        {
            Name = name,
            Location = "Tallinn",
            StartDate = DateTime.UtcNow.AddDays(startInDays),
            EndDate = DateTime.UtcNow.AddDays(startInDays + 2),
            TimeZone = "Europe/Tallinn"
        }, token));
        var festival = await response.Content.ReadFromJsonAsync<IdResponse>();

        foreach (var status in statuses)
        {
            var statusResponse = await _client.SendAsync(Request(
                HttpMethod.Post, $"/festivals/{festival!.Id}/status", new { Status = status }, token));

            statusResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        return (festival!.Id, name);
    }

    private async Task<List<PublicFestivalDto>> GetPublicAsync()
    {
        var response = await _client.GetAsync("/festivals/public");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return (await response.Content.ReadFromJsonAsync<List<PublicFestivalDto>>())!;
    }

    [Fact]
    public async Task GetPublic_WithoutToken_ReturnsOk()
    {
        var response = await _client.GetAsync("/festivals/public");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetPublic_ReturnsOnlyFestivalsOnSale()
    {
        var token = await RegisterAndLoginAsync();
        var draft = await CreateFestivalAsync(token, 30);
        var published = await CreateFestivalAsync(token, 30, "Published");
        var onSale = await CreateFestivalAsync(token, 30, "Published", "OnSale");

        var festivals = await GetPublicAsync();

        festivals.Select(f => f.Id).Should().Contain(onSale.Id);
        festivals.Select(f => f.Id).Should().NotContain(draft.Id);
        festivals.Select(f => f.Id).Should().NotContain(published.Id);
    }

    [Fact]
    public async Task GetPublic_ReturnsFestivalsOfAllOrganizers()
    {
        var firstToken = await RegisterAndLoginAsync();
        var secondToken = await RegisterAndLoginAsync();
        var first = await CreateFestivalAsync(firstToken, 30, "Published", "OnSale");
        var second = await CreateFestivalAsync(secondToken, 30, "Published", "OnSale");

        var festivals = await GetPublicAsync();

        festivals.Select(f => f.Id).Should().Contain([first.Id, second.Id]);
    }

    [Fact]
    public async Task GetPublic_SortsFestivalsByStartDate()
    {
        var token = await RegisterAndLoginAsync();
        var later = await CreateFestivalAsync(token, 90, "Published", "OnSale");
        var earlier = await CreateFestivalAsync(token, 10, "Published", "OnSale");

        var festivals = await GetPublicAsync();
        var ids = festivals.Select(f => f.Id).ToList();

        ids.IndexOf(earlier.Id).Should().BeLessThan(ids.IndexOf(later.Id));
    }

    [Fact]
    public async Task GetPublic_DoesNotExposeOrganizerId()
    {
        var token = await RegisterAndLoginAsync();
        await CreateFestivalAsync(token, 30, "Published", "OnSale");

        var response = await _client.GetAsync("/festivals/public");
        var json = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(json);
        var first = document.RootElement.EnumerateArray().First();

        first.TryGetProperty("organizerId", out _).Should().BeFalse();
        first.TryGetProperty("status", out _).Should().BeFalse();
    }

    [Fact]
    public async Task GetPublic_ReturnsFestivalDetails()
    {
        var token = await RegisterAndLoginAsync();
        var onSale = await CreateFestivalAsync(token, 30, "Published", "OnSale");

        var festivals = await GetPublicAsync();
        var festival = festivals.Single(f => f.Id == onSale.Id);

        festival.Name.Should().Be(onSale.Name);
        festival.Location.Should().Be("Tallinn");
        festival.TimeZone.Should().Be("Europe/Tallinn");
    }
}
