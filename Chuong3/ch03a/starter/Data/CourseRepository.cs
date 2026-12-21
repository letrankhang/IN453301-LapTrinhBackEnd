using EduHub.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Api.Data;

public class CourseRepository : ICourseRepository
{
    private readonly AppDbContext _db;
    public CourseRepository(AppDbContext db) => _db = db;

    // TODO(ch3a-T4): tracked entity by id (FirstOrDefaultAsync); null when not found.
    public Task<Course?> GetByIdAsync(int id) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): read model for one course: AsNoTracking + Where + Select to CourseSummary,
    //   RegisteredCount = number of registrations whose Status != Cancelled.
    public Task<CourseSummary?> GetSummaryAsync(int id) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T6): AsNoTracking; when search is not blank filter with EF.Functions.ILike(c.Title, $"%{search}%");
    //   OrderBy title, Skip/Take for the page, Select to CourseSummary with the active registration count
    //   as a subquery. The whole list must be ONE SQL statement (no query inside a loop).
    public Task<IReadOnlyList<CourseSummary>> SearchAsync(string? search, int page, int size)
        => throw new NotImplementedException("TODO(ch3a-T6)");

    // TODO(ch3a-T4): AnyAsync on the title, ignoring the course with id == exceptId when it is given.
    public Task<bool> TitleExistsAsync(string title, int? exceptId = null) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): AnyAsync on registrations of this course.
    public Task<bool> HasRegistrationsAsync(int id) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): mark as Added / Removed; SaveChangesAsync actually writes.
    public void Add(Course course) => throw new NotImplementedException("TODO(ch3a-T4)");
    public void Remove(Course course) => throw new NotImplementedException("TODO(ch3a-T4)");
    public Task<int> SaveChangesAsync() => throw new NotImplementedException("TODO(ch3a-T4)");
}
