using System.Net;
using System.Net.Http.Json;
using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Tests.Support;

namespace EduHub.Api.Tests.Integration;

// ch3c-T4: integration tests for registrations. Each test creates its own course and members,
// so the tests do not depend on each other or on the order they run in.
public class RegistrationsApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;
    public RegistrationsApiTests(ApiFactory factory) => _client = factory.CreateClient();

    private async Task<int> NewCourseAsync(int capacity)
    {
        var response = await _client.PostJsonAsync("/api/courses",
            new { title = $"Course {Guid.NewGuid():N}", capacity, fee = 0 });
        return (await response.ReadAsync<CourseDto>()).Id;
    }

    private async Task<int> NewMemberAsync()
    {
        var response = await _client.PostJsonAsync("/api/members",
            new { fullName = "Member", email = $"m.{Guid.NewGuid():N}@dthu.edu.vn" });
        return (await response.ReadAsync<MemberDto>()).Id;
    }

    [Fact]
    public async Task Register_Returns201_WithPendingStatus()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        var response = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.ReadAsync<RegistrationDto>();
        Assert.Equal(RegistrationStatus.Pending, dto.Status);
    }

    [Fact]
    public async Task Register_Twice_Returns409()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        var first = await RegisterAsync(course, member);
        var second = await RegisterAsync(course, member);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_WhenCourseIsFull_Returns409()
    {
        var course = await NewCourseAsync(1);

        var first = await RegisterAsync(course, await NewMemberAsync());
        var second = await RegisterAsync(course, await NewMemberAsync());

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_MissingCourseOrMember_Returns404()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await RegisterAsync(999999, member)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RegisterAsync(course, 999999)).StatusCode);
    }

    [Fact]
    public async Task Register_MemberIdZero_Returns400()
    {
        var response = await RegisterAsync(await NewCourseAsync(5), 0);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_ConfirmThenCancel_Returns200_ThenConfirmAgainReturns409()
    {
        var register = await RegisterAsync(await NewCourseAsync(5), await NewMemberAsync());
        var id = (await register.ReadAsync<RegistrationDto>()).Id;

        var confirm = await PatchAsync(id, "confirmed");
        var cancel = await PatchAsync(id, "cancelled");
        var confirmAgain = await PatchAsync(id, "confirmed");

        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.Equal(RegistrationStatus.Confirmed, (await confirm.ReadAsync<RegistrationDto>()).Status);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(RegistrationStatus.Cancelled, (await cancel.ReadAsync<RegistrationDto>()).Status);
        Assert.Equal(HttpStatusCode.Conflict, confirmAgain.StatusCode);
    }

    [Fact]
    public async Task ListByCourse_FiltersByStatus()
    {
        var course = await NewCourseAsync(5);
        var confirmed = await (await RegisterAsync(course, await NewMemberAsync())).ReadAsync<RegistrationDto>();
        await RegisterAsync(course, await NewMemberAsync());   // stays pending
        await PatchAsync(confirmed.Id, "confirmed");

        var all = await _client.GetAsync($"/api/courses/{course}/registrations");
        var filtered = await _client.GetAsync($"/api/courses/{course}/registrations?status=confirmed");

        Assert.Equal(2, (await all.ReadAsync<List<RegistrationDto>>()).Count);
        Assert.Equal(confirmed.Id, Assert.Single(await filtered.ReadAsync<List<RegistrationDto>>()).Id);
    }

    private Task<HttpResponseMessage> RegisterAsync(int course, int member)
        => _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

    private Task<HttpResponseMessage> PatchAsync(int registration, string status)
        => _client.PatchAsJsonAsync($"/api/registrations/{registration}", new { status });
}
