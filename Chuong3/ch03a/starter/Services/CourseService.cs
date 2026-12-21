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

    public async Task<CourseDetailDto?> GetAsync(int id) => (await _courses.GetSummaryAsync(id))?.ToDto();

    public async Task<ServiceResult<CourseDto>> CreateAsync(CreateCourseRequest request)
    {
        var entity = request.ToEntity();
        if (await _courses.TitleExistsAsync(entity.Title))
            return ServiceResult<CourseDto>.Conflict($"A course titled '{entity.Title}' already exists.");

        _courses.Add(entity);
        await _courses.SaveChangesAsync();
        return ServiceResult<CourseDto>.Ok(entity.ToDto());
    }

    public async Task<ServiceResult<CourseDto>> UpdateAsync(int id, UpdateCourseRequest request)
    {
        var entity = await _courses.GetByIdAsync(id);
        if (entity is null)
            return ServiceResult<CourseDto>.NotFound($"Course {id} was not found.");

        var title = request.Title.Trim();
        if (await _courses.TitleExistsAsync(title, exceptId: id))
            return ServiceResult<CourseDto>.Conflict($"A course titled '{title}' already exists.");

        request.ApplyTo(entity);
        await _courses.SaveChangesAsync();
        return ServiceResult<CourseDto>.Ok(entity.ToDto());
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id)
    {
        var entity = await _courses.GetByIdAsync(id);
        if (entity is null)
            return ServiceResult<bool>.NotFound($"Course {id} was not found.");
        if (await _courses.HasRegistrationsAsync(id))
            return ServiceResult<bool>.Conflict($"Course {id} has registrations and cannot be deleted.");

        _courses.Remove(entity);
        await _courses.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }
}
