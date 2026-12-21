using EduHub.Api.Data;
using EduHub.Api.Dtos;
using EduHub.Api.Mapping;

namespace EduHub.Api.Services;

public class CourseService : ICourseService
{
    private readonly ICourseRepository _courses;
    public CourseService(ICourseRepository courses) => _courses = courses;

    // TODO(ch3a-T6): repository.SearchAsync, then map each CourseSummary with ToDto().
    public Task<IReadOnlyList<CourseDetailDto>> GetAllAsync(string? search, int page, int size)
        => throw new NotImplementedException("TODO(ch3a-T6)");

    // TODO(ch3a-T4): repository.GetSummaryAsync mapped to CourseDetailDto; null when not found.
    public Task<CourseDetailDto?> GetAsync(int id) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): Conflict when the (trimmed) title already exists; otherwise ToEntity, Add, SaveChangesAsync,
    //   return Ok(entity.ToDto()).
    public Task<ServiceResult<CourseDto>> CreateAsync(CreateCourseRequest request)
        => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): NotFound when the course is missing; Conflict when ANOTHER course has the title;
    //   otherwise request.ApplyTo(entity) and SaveChangesAsync.
    public Task<ServiceResult<CourseDto>> UpdateAsync(int id, UpdateCourseRequest request)
        => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): NotFound when missing; Conflict when HasRegistrationsAsync; otherwise Remove and save.
    public Task<ServiceResult<bool>> DeleteAsync(int id) => throw new NotImplementedException("TODO(ch3a-T4)");
}
