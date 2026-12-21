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

    // TODO(ch3a-T6): NotFound when the course is missing. Otherwise AsNoTracking + Where(courseId and optional status)
    //   + OrderBy Id + Select straight to RegistrationDto (member name through r.Member.FullName: a JOIN, not Include).
    public Task<ServiceResult<IReadOnlyList<RegistrationDto>>> GetByCourseAsync(int courseId, RegistrationStatus? status)
        => throw new NotImplementedException("TODO(ch3a-T6)");

    // TODO(ch3a-T5): load the course with Include(c => c.Registrations); NotFound for a missing course or member;
    //   Conflict when the member already has a registration for the course;
    //   Conflict when the number of non-cancelled registrations >= Capacity;
    //   otherwise add Registration(Status = Pending, RegisteredAt = _clock.UtcNow) and SaveChangesAsync.
    //   Catch DbUpdateException whose InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
    //   and return Conflict (two concurrent requests can both pass the check).
    public Task<ServiceResult<RegistrationDto>> RegisterAsync(int courseId, int memberId)
        => throw new NotImplementedException("TODO(ch3a-T5)");

    // TODO(ch3a-T5): NotFound when missing (Include the member). Allowed changes: pending -> confirmed,
    //   pending -> cancelled, confirmed -> cancelled; anything else is a Conflict. Then save and return the DTO.
    public Task<ServiceResult<RegistrationDto>> ChangeStatusAsync(int id, RegistrationStatus newStatus)
        => throw new NotImplementedException("TODO(ch3a-T5)");
}
