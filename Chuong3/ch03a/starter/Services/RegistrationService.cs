using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Mapping;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduHub.Api.Services;

public class RegistrationService : IRegistrationService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public RegistrationService(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<ServiceResult<IReadOnlyList<RegistrationDto>>> GetByCourseAsync(int courseId, RegistrationStatus? status)
    {
        if (!await _db.Courses.AnyAsync(c => c.Id == courseId))
            return ServiceResult<IReadOnlyList<RegistrationDto>>.NotFound($"Course {courseId} was not found.");

        var query = _db.Registrations.AsNoTracking().Where(r => r.CourseId == courseId);
        if (status is not null)
            query = query.Where(r => r.Status == status);

        // r.Member.FullName is translated to a JOIN; no Include is needed.
        var list = await query
            .OrderBy(r => r.Id)
            .Select(r => new RegistrationDto(
                r.Id, r.MemberId, r.Member.FullName, r.CourseId, r.Status, r.RegisteredAt))
            .ToListAsync();
        return ServiceResult<IReadOnlyList<RegistrationDto>>.Ok(list);
    }

    public async Task<ServiceResult<RegistrationDto>> RegisterAsync(int courseId, int memberId)
    {
        var course = await _db.Courses.Include(c => c.Registrations).FirstOrDefaultAsync(c => c.Id == courseId);
        if (course is null)
            return ServiceResult<RegistrationDto>.NotFound($"Course {courseId} was not found.");

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member is null)
            return ServiceResult<RegistrationDto>.NotFound($"Member {memberId} was not found.");

        if (course.Registrations.Any(r => r.MemberId == memberId))
            return AlreadyRegistered(courseId, memberId);

        if (course.Registrations.Count(r => r.Status != RegistrationStatus.Cancelled) >= course.Capacity)
            return ServiceResult<RegistrationDto>.Conflict($"Course {courseId} is full.");

        var registration = new Registration
        {
            Course = course,
            Member = member,
            Status = RegistrationStatus.Pending,
            RegisteredAt = _clock.UtcNow,
        };
        _db.Registrations.Add(registration);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two concurrent requests can both pass the check above; the unique index decides.
            return AlreadyRegistered(courseId, memberId);
        }

        return ServiceResult<RegistrationDto>.Ok(registration.ToDto());
    }

    public async Task<ServiceResult<RegistrationDto>> ChangeStatusAsync(int id, RegistrationStatus newStatus)
    {
        var registration = await _db.Registrations.Include(r => r.Member).FirstOrDefaultAsync(r => r.Id == id);
        if (registration is null)
            return ServiceResult<RegistrationDto>.NotFound($"Registration {id} was not found.");

        if (!CanChange(registration.Status, newStatus))
            return ServiceResult<RegistrationDto>.Conflict(
                $"Cannot change a registration from {registration.Status} to {newStatus}.");

        registration.Status = newStatus;
        await _db.SaveChangesAsync();
        return ServiceResult<RegistrationDto>.Ok(registration.ToDto());
    }

    private static bool CanChange(RegistrationStatus from, RegistrationStatus to) => (from, to) switch
    {
        (RegistrationStatus.Pending, RegistrationStatus.Confirmed) => true,
        (RegistrationStatus.Pending, RegistrationStatus.Cancelled) => true,
        (RegistrationStatus.Confirmed, RegistrationStatus.Cancelled) => true,
        _ => false,
    };

    private static ServiceResult<RegistrationDto> AlreadyRegistered(int courseId, int memberId)
        => ServiceResult<RegistrationDto>.Conflict($"Member {memberId} is already registered for course {courseId}.");
}
