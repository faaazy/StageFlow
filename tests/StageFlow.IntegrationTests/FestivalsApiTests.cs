using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using StageFlow.IntegrationTests.Infrastructure;

namespace StageFlow.IntegrationTests;

public class FestivalsApiTests(StageFlowApiFactory factory)
    : IClassFixture<StageFlowApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record RegisterResponse(Guid UserId);

    private record LoginResponse(string AccessToken);

    private record FestivalResponseDto(Guid Id, Guid OrganizerId, string Name, string Status);

    private static HttpRequestMessage ChangeStatusRequest(Guid id, object body, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/festivals/{id}/status")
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

    private static HttpRequestMessage UpdateFestivalRequest(Guid id, object body, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/festivals/{id}")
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

    private static object UpdatedFestivalBody() => new
    {
        Name = "Renamed Fest",
        Location = "Tallinn",
        StartDate = DateTime.UtcNow.AddDays(40),
        EndDate = DateTime.UtcNow.AddDays(42),
        TimeZone = "Europe/Tallinn"
    };

    private async Task<(Guid UserId, string Token)> RegisterAndLoginAsync()
    {
        var email = $"test-{Guid.NewGuid():N}@example.com";
        var password = "StrongPass123!";

        var registerResponse = await _client.PostAsJsonAsync(
            "/auth/register", new { Email = email, Password = password });
        var registered = await registerResponse.Content
            .ReadFromJsonAsync<RegisterResponse>();

        var loginResponse = await _client.PostAsJsonAsync(
            "/auth/login", new { Email = email, Password = password });
        var login = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        return (registered!.UserId, login!.AccessToken);
    }

    private static object ValidFestivalBody() => new
    {
        Name = "Test Fest",
        Location = "Moscow",
        StartDate = DateTime.UtcNow.AddDays(30),
        EndDate = DateTime.UtcNow.AddDays(32),
        TimeZone = "Europe/Moscow"
    };

    private static HttpRequestMessage CreateFestivalRequest(object body, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/festivals")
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

    private static HttpRequestMessage GetFestivalRequest(Guid id, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/festivals/{id}");

        if (token is not null)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    [Fact]
    public async Task Create_WithoutToken_ReturnsUnauthorized()
    {
        var request = CreateFestivalRequest(ValidFestivalBody(), token: null);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Create_WithToken_ReturnsCreatedWithOrganizerFromToken()
    {
        var (userId, token) = await RegisterAndLoginAsync();

        var request = CreateFestivalRequest(ValidFestivalBody(), token);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var festival = await response.Content
            .ReadFromJsonAsync<FestivalResponseDto>();

        festival.Should().NotBeNull();
        festival.OrganizerId.Should().Be(userId);
    }

    [Fact]
    public async Task Create_WithEndBeforeStart_ReturnsBadRequest()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var body = new
        {
            Name = "Test Fest",
            Location = "Moscow",
            StartDate = DateTime.UtcNow.AddDays(32),
            EndDate = DateTime.UtcNow.AddDays(30),
            TimeZone = "Europe/Moscow"
        };

        var request = CreateFestivalRequest(body, token);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithDateWithoutTimezone_ReturnsBadRequest()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var json = """
        {
            "name": "Test Fest",
            "location": "Moscow",
            "startDate": "2026-11-01T10:00:00",
            "endDate": "2026-11-03T10:00:00",
            "timeZone": "Europe/Moscow"
        }
        """;

        var request = new HttpRequestMessage(HttpMethod.Post, "/festivals")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Get_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.SendAsync(
            GetFestivalRequest(Guid.NewGuid(), token: null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Get_ExistingFestival_ReturnsOk()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var createResponse = await _client.SendAsync(
            CreateFestivalRequest(ValidFestivalBody(), token));
        var created = await createResponse.Content
            .ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(
            GetFestivalRequest(created!.Id, token));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var festival = await response.Content
            .ReadFromJsonAsync<FestivalResponseDto>();

        festival!.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task Get_UnknownFestival_ReturnsNotFound()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(
            GetFestivalRequest(Guid.NewGuid(), token));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_ByOrganizer_ChangesFestival()
    {
        var (_, token) = await RegisterAndLoginAsync();
        var created = await (await _client.SendAsync(
                CreateFestivalRequest(ValidFestivalBody(), token)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(
            UpdateFestivalRequest(created!.Id, UpdatedFestivalBody(), token));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var reloaded = await (await _client.SendAsync(
                GetFestivalRequest(created.Id, token)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        reloaded!.Name.Should().Be("Renamed Fest");
    }

    [Fact]
    public async Task Update_ByAnotherUser_ReturnsForbiddenAndDoesNotChange()
    {
        var (_, ownerToken) = await RegisterAndLoginAsync();
        var (_, strangerToken) = await RegisterAndLoginAsync();
        var created = await (await _client.SendAsync(
                CreateFestivalRequest(ValidFestivalBody(), ownerToken)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(
            UpdateFestivalRequest(created!.Id, UpdatedFestivalBody(), strangerToken));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var reloaded = await (await _client.SendAsync(
                GetFestivalRequest(created.Id, ownerToken)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        reloaded!.Name.Should().Be("Test Fest");
    }

    [Fact]
    public async Task Update_UnknownFestival_ReturnsNotFound()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(
            UpdateFestivalRequest(Guid.NewGuid(), UpdatedFestivalBody(), token));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.SendAsync(
            UpdateFestivalRequest(Guid.NewGuid(), UpdatedFestivalBody(), token: null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMine_WithoutToken_ReturnsUnauthorized()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/festivals/mine");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMine_ForNewUser_ReturnsEmptyList()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var request = new HttpRequestMessage(HttpMethod.Get, "/festivals/mine");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var festivals = await response.Content
            .ReadFromJsonAsync<List<FestivalResponseDto>>();

        festivals.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyOwnFestivals()
    {
        var (userId, token) = await RegisterAndLoginAsync();
        var (_, otherToken) = await RegisterAndLoginAsync();

        await _client.SendAsync(CreateFestivalRequest(ValidFestivalBody(), token));
        await _client.SendAsync(CreateFestivalRequest(ValidFestivalBody(), token));
        await _client.SendAsync(CreateFestivalRequest(ValidFestivalBody(), otherToken));

        var request = new HttpRequestMessage(HttpMethod.Get, "/festivals/mine");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        var festivals = await response.Content
            .ReadFromJsonAsync<List<FestivalResponseDto>>();

        festivals.Should().HaveCount(2);
        festivals.Should().OnlyContain(f => f.OrganizerId == userId);
    }

    [Fact]
    public async Task Create_ReturnsDraftStatusAsString()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(
            CreateFestivalRequest(ValidFestivalBody(), token));

        var festival = await response.Content.ReadFromJsonAsync<FestivalResponseDto>();

        festival!.Status.Should().Be("Draft");
    }

    [Fact]
    public async Task ChangeStatus_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.SendAsync(ChangeStatusRequest(
            Guid.NewGuid(), new { Status = "Published" }, token: null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangeStatus_ValidTransition_ChangesStatus()
    {
        var (_, token) = await RegisterAndLoginAsync();
        var created = await (await _client.SendAsync(
                CreateFestivalRequest(ValidFestivalBody(), token)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(ChangeStatusRequest(
            created!.Id, new { Status = "Published" }, token));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var reloaded = await (await _client.SendAsync(
                GetFestivalRequest(created.Id, token)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        reloaded!.Status.Should().Be("Published");
    }

    [Fact]
    public async Task ChangeStatus_InvalidTransition_ReturnsBadRequestAndDoesNotChange()
    {
        var (_, token) = await RegisterAndLoginAsync();
        var created = await (await _client.SendAsync(
                CreateFestivalRequest(ValidFestivalBody(), token)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(ChangeStatusRequest(
            created!.Id, new { Status = "Live" }, token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var reloaded = await (await _client.SendAsync(
                GetFestivalRequest(created.Id, token)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        reloaded!.Status.Should().Be("Draft");
    }

    [Fact]
    public async Task ChangeStatus_ByAnotherUser_ReturnsForbiddenAndDoesNotChange()
    {
        var (_, ownerToken) = await RegisterAndLoginAsync();
        var (_, strangerToken) = await RegisterAndLoginAsync();
        var created = await (await _client.SendAsync(
                CreateFestivalRequest(ValidFestivalBody(), ownerToken)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(ChangeStatusRequest(
            created!.Id, new { Status = "Published" }, strangerToken));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var reloaded = await (await _client.SendAsync(
                GetFestivalRequest(created.Id, ownerToken)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        reloaded!.Status.Should().Be("Draft");
    }

    [Fact]
    public async Task ChangeStatus_UnknownFestival_ReturnsNotFound()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(ChangeStatusRequest(
            Guid.NewGuid(), new { Status = "Published" }, token));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangeStatus_WithUnknownStatusValue_ReturnsBadRequest()
    {
        var (_, token) = await RegisterAndLoginAsync();
        var created = await (await _client.SendAsync(
                CreateFestivalRequest(ValidFestivalBody(), token)))
            .Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(ChangeStatusRequest(
            created!.Id, new { Status = "Nonsense" }, token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static object FestivalBodyWithTimeZone(string timeZone) => new
    {
        Name = "Zone Fest",
        Location = "Somewhere",
        StartDate = DateTime.UtcNow.AddDays(30),
        EndDate = DateTime.UtcNow.AddDays(32),
        TimeZone = timeZone
    };

    [Theory]
    [InlineData("Europe/Tallinn")]
    [InlineData("America/New_York")]
    [InlineData("UTC")]
    public async Task Create_WithValidTimeZone_ReturnsCreated(string timeZone)
    {
        var (_, token) = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(
            CreateFestivalRequest(FestivalBodyWithTimeZone(timeZone), token));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("Czech Republic/Prague")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithInvalidTimeZone_ReturnsBadRequest(string timeZone)
    {
        var (_, token) = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(
            CreateFestivalRequest(FestivalBodyWithTimeZone(timeZone), token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("Europe/Tallinn")]
    [InlineData("America/New_York")]
    [InlineData("UTC")]
    public async Task Update_WithValidTimeZone_ReturnsOk(string timeZone)
    {
        var (_, token) = await RegisterAndLoginAsync();
        var created = await _client.SendAsync(CreateFestivalRequest(ValidFestivalBody(), token));
        var festival = await created.Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(
            UpdateFestivalRequest(festival!.Id, FestivalBodyWithTimeZone(timeZone), token));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("Czech Republic/Prague")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_WithInvalidTimeZone_ReturnsBadRequest(string timeZone)
    {
        var (_, token) = await RegisterAndLoginAsync();
        var created = await _client.SendAsync(CreateFestivalRequest(ValidFestivalBody(), token));
        var festival = await created.Content.ReadFromJsonAsync<FestivalResponseDto>();

        var response = await _client.SendAsync(
            UpdateFestivalRequest(festival!.Id, FestivalBodyWithTimeZone(timeZone), token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static HttpRequestMessage DeleteFestivalRequest(Guid id, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/festivals/{id}");

        if (token is not null)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }

    private async Task<Guid> CreateDraftFestivalAsync(string token)
    {
        var response = await _client.SendAsync(CreateFestivalRequest(ValidFestivalBody(), token));
        var festival = await response.Content.ReadFromJsonAsync<FestivalResponseDto>();

        return festival!.Id;
    }

    [Fact]
    public async Task Delete_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.SendAsync(DeleteFestivalRequest(Guid.NewGuid(), token: null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Delete_NotExistingFestival_ReturnsNotFound()
    {
        var (_, token) = await RegisterAndLoginAsync();

        var response = await _client.SendAsync(DeleteFestivalRequest(Guid.NewGuid(), token));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_OwnDraftFestival_ReturnsNoContentAndFestivalIsGone()
    {
        var (_, token) = await RegisterAndLoginAsync();
        var festivalId = await CreateDraftFestivalAsync(token);

        var response = await _client.SendAsync(DeleteFestivalRequest(festivalId, token));
        var reloaded = await _client.SendAsync(GetFestivalRequest(festivalId, token));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        reloaded.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_ByAnotherUser_ReturnsForbiddenAndFestivalRemains()
    {
        var (_, ownerToken) = await RegisterAndLoginAsync();
        var (_, strangerToken) = await RegisterAndLoginAsync();
        var festivalId = await CreateDraftFestivalAsync(ownerToken);

        var response = await _client.SendAsync(DeleteFestivalRequest(festivalId, strangerToken));
        var reloaded = await _client.SendAsync(GetFestivalRequest(festivalId, ownerToken));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        reloaded.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Delete_PublishedFestival_ReturnsConflictAndFestivalRemains()
    {
        var (_, token) = await RegisterAndLoginAsync();
        var festivalId = await CreateDraftFestivalAsync(token);
        await _client.SendAsync(ChangeStatusRequest(festivalId, new { Status = "Published" }, token));

        var response = await _client.SendAsync(DeleteFestivalRequest(festivalId, token));
        var reloaded = await _client.SendAsync(GetFestivalRequest(festivalId, token));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        reloaded.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Delete_DraftFestivalWithStage_ReturnsNoContent()
    {
        var (_, token) = await RegisterAndLoginAsync();
        var festivalId = await CreateDraftFestivalAsync(token);

        var stageRequest = new HttpRequestMessage(HttpMethod.Post, $"/festivals/{festivalId}/stages")
        {
            Content = JsonContent.Create(new { Name = "Main Stage" })
        };
        stageRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var stageResponse = await _client.SendAsync(stageRequest);
        stageResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await _client.SendAsync(DeleteFestivalRequest(festivalId, token));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}