using EduHub.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Api.Data;

public class CourseRepository : ICourseRepository
{
    private readonly AppDbContext _db;
    public CourseRepository(AppDbContext db) => _db = db;

    public Task<Course?> GetByIdAsync(int id) => _db.Courses.FirstOrDefaultAsync(c => c.Id == id);

    public Task<CourseSummary?> GetSummaryAsync(int id)
        => _db.Courses.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CourseSummary(c.Id, c.Title, c.Capacity, c.Fee,
                c.Registrations.Count(r => r.Status != RegistrationStatus.Cancelled)))
            .FirstOrDefaultAsync();

    // TODO(ch3a-T6): AsNoTracking; when search is not blank filter with EF.Functions.ILike(c.Title, $"%{search}%");
    //   OrderBy title, Skip/Take for the page, Select to CourseSummary with the active registration count
    //   as a subquery. The whole list must be ONE SQL statement (no query inside a loop).
    public Task<IReadOnlyList<CourseSummary>> SearchAsync(string? search, int page, int size)
        => throw new NotImplementedException("TODO(ch3a-T6)");

    public Task<bool> TitleExistsAsync(string title, int? exceptId = null)
        => _db.Courses.AnyAsync(c => c.Title == title && (exceptId == null || c.Id != exceptId));

    public Task<bool> HasRegistrationsAsync(int id) => _db.Registrations.AnyAsync(r => r.CourseId == id);

    public void Add(Course course) => _db.Courses.Add(course);
    public void Remove(Course course) => _db.Courses.Remove(course);
    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
