using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Services;
using EduHub.Api.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace EduHub.Api.Tests.Unit;

// ch3c-T3: unit tests of RegistrationService. It uses the DbContext directly, so the test gives it an InMemory
// database (TestDb.Create) and a FakeClock instead of PostgreSQL and the system clock.
public class RegistrationServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FakeClock _clock = new();
    private readonly RegistrationService _service;

    public RegistrationServiceTests()
        => _service = new RegistrationService(_db, _clock, NullLogger<RegistrationService>.Instance);

    public void Dispose() => _db.Dispose();

    private async Task<(Course course, Member member)> ArrangeAsync(int capacity = 5)
    {
        var course = new Course { Title = "Course " + Guid.NewGuid(), Capacity = capacity };
        var member = new Member { FullName = "Member", Email = Guid.NewGuid() + "@dthu.edu.vn" };
        _db.AddRange(course, member);
        await _db.SaveChangesAsync();
        return (course, member);
    }

    [Fact]
    public async Task Register_UsesTheClockForRegisteredAt()
    {
        var (course, member) = await ArrangeAsync();

        var result = await _service.RegisterAsync(course.Id, member.Id);

        Assert.Equal(ErrorKind.None, result.Error);
        Assert.Equal(RegistrationStatus.Pending, result.Value!.Status);
        Assert.Equal(_clock.UtcNow, result.Value.RegisteredAt);   // frozen time: an exact comparison is possible
    }

    [Fact]
    public async Task Register_SameMemberTwice_ReturnsConflict()
    {
        var (course, member) = await ArrangeAsync();
        await _service.RegisterAsync(course.Id, member.Id);

        var second = await _service.RegisterAsync(course.Id, member.Id);

        Assert.Equal(ErrorKind.Conflict, second.Error);
        Assert.Single(_db.Registrations);
    }

    // Only a non-cancelled registration occupies a seat.
    [Theory]
    [InlineData(RegistrationStatus.Pending, ErrorKind.Conflict)]
    [InlineData(RegistrationStatus.Confirmed, ErrorKind.Conflict)]
    [InlineData(RegistrationStatus.Cancelled, ErrorKind.None)]
    public async Task Register_FullnessIgnoresCancelledRegistrations(RegistrationStatus existing, ErrorKind expected)
    {
        var (course, first) = await ArrangeAsync(capacity: 1);
        await AddRegistrationAsync(course, first, existing);
        var (_, second) = await ArrangeAsync();

        var result = await _service.RegisterAsync(course.Id, second.Id);

        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public async Task Register_UnknownCourseOrMember_ReturnsNotFound()
    {
        var (course, member) = await ArrangeAsync();

        var noCourse = await _service.RegisterAsync(999, member.Id);
        var noMember = await _service.RegisterAsync(course.Id, 999);

        Assert.Equal(ErrorKind.NotFound, noCourse.Error);
        Assert.Equal(ErrorKind.NotFound, noMember.Error);
        Assert.Empty(_db.Registrations);
    }

    [Theory]
    [InlineData(RegistrationStatus.Pending, RegistrationStatus.Confirmed, true)]
    [InlineData(RegistrationStatus.Pending, RegistrationStatus.Cancelled, true)]
    [InlineData(RegistrationStatus.Confirmed, RegistrationStatus.Cancelled, true)]
    [InlineData(RegistrationStatus.Pending, RegistrationStatus.Pending, false)]
    [InlineData(RegistrationStatus.Confirmed, RegistrationStatus.Pending, false)]
    [InlineData(RegistrationStatus.Confirmed, RegistrationStatus.Confirmed, false)]
    [InlineData(RegistrationStatus.Cancelled, RegistrationStatus.Pending, false)]
    [InlineData(RegistrationStatus.Cancelled, RegistrationStatus.Confirmed, false)]
    [InlineData(RegistrationStatus.Cancelled, RegistrationStatus.Cancelled, false)]
    public async Task ChangeStatus_OnlyAllowedTransitionsSucceed(RegistrationStatus from, RegistrationStatus to, bool allowed)
    {
        var (course, member) = await ArrangeAsync();
        var registration = await AddRegistrationAsync(course, member, from);

        var result = await _service.ChangeStatusAsync(registration.Id, to);

        _db.ChangeTracker.Clear();   // read the stored row, not the tracked object
        var stored = (await _db.Registrations.FindAsync(registration.Id))!.Status;
        Assert.Equal(allowed ? ErrorKind.None : ErrorKind.Conflict, result.Error);
        Assert.Equal(allowed ? to : from, stored);
    }

    private async Task<Registration> AddRegistrationAsync(Course course, Member member, RegistrationStatus status)
    {
        var registration = new Registration { Course = course, Member = member, Status = status, RegisteredAt = _clock.UtcNow };
        _db.Registrations.Add(registration);
        await _db.SaveChangesAsync();
        return registration;
    }
}
