using System.Net;
using System.Text.Json;
using EduHub.Api.Dtos;
using EduHub.Api.Tests.Support;

namespace EduHub.Api.Tests.Integration;

// ch3c-T4: integration tests. The whole API (routing, validation, controller, service, EF Core) runs in memory
// through WebApplicationFactory (see Support/ApiFactory.cs: PostgreSQL is replaced by the InMemory provider).
// Note: GET /api/courses?search=... uses EF.Functions.ILike, which exists only for PostgreSQL, so do not test it here;
// the Postman collection covers it against the real database.
public class CoursesApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public CoursesApiTests(ApiFactory factory)
    {
        factory.SeedAsync().GetAwaiter().GetResult();   // same sample data as Development (courses 1-4, members 1-5)
        _client = factory.CreateClient();
    }

    private static string UniqueTitle(string prefix) => $"{prefix} {Guid.NewGuid():N}";

    [Fact]
    public async Task GetCourse_Existing_Returns200_WithRegisteredCount()
    {
        var response = await _client.GetAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var course = await response.ReadAsync<CourseDetailDto>();
        Assert.Equal("Lập trình Web", course.Title);
        Assert.Equal(3, course.RegisteredCount);   // seed: 3 active registrations
    }

    [Fact]
    public async Task CreateCourse_Valid_Returns201_WithLocationHeader()
    {
        var title = UniqueTitle("Docker");

        var response = await _client.PostJsonAsync("/api/courses", new { title, capacity = 10, fee = 500_000 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var course = await response.ReadAsync<CourseDto>();
        Assert.Equal(title, course.Title);
        Assert.EndsWith($"/api/courses/{course.Id}", response.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("", 10, 0, "Title")]
    [InlineData("We", 10, 0, "Title")]
    [InlineData("Valid title", 0, 0, "Capacity")]
    [InlineData("Valid title", 10, -1, "Fee")]
    public async Task CreateCourse_InvalidBody_Returns400_ProblemJson(string title, int capacity, int fee, string field)
    {
        var response = await _client.PostJsonAsync("/api/courses", new { title, capacity, fee });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertProblemJson(response);
        var body = await response.ReadAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _), $"errors must name {field}: {body}");
    }

    [Fact]
    public async Task GetCourse_Missing_Returns404_ProblemJson()
    {
        var response = await _client.GetAsync("/api/courses/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertProblemJson(response);
    }

    [Fact]
    public async Task CreateCourse_DuplicateTitle_Returns409()
    {
        var response = await _client.PostJsonAsync("/api/courses", new { title = "Lập trình Web", capacity = 10, fee = 0 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        AssertProblemJson(response);
    }

    [Fact]
    public async Task DeleteCourse_WithRegistrations_Returns409()
    {
        var response = await _client.DeleteAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/courses/1")).StatusCode);   // still there
    }

    [Fact]
    public async Task DeleteCourse_WithoutRegistrations_Returns204_ThenGetReturns404()
    {
        var create = await _client.PostJsonAsync("/api/courses", new { title = UniqueTitle("Delete me"), capacity = 1, fee = 0 });
        var id = (await create.ReadAsync<CourseDto>()).Id;

        var delete = await _client.DeleteAsync($"/api/courses/{id}");
        var get = await _client.GetAsync($"/api/courses/{id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    private static void AssertProblemJson(HttpResponseMessage response)
        => Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
}
