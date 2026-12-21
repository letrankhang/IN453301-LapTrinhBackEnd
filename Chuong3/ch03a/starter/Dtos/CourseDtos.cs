using System.ComponentModel.DataAnnotations;

namespace EduHub.Api.Dtos;

/// <summary>Response DTO: the stored fields of a course.</summary>
public record CourseDto(int Id, string Title, int Capacity, decimal Fee);

/// <summary>Response DTO: a course plus the number of active (non-cancelled) registrations.</summary>
public record CourseDetailDto(int Id, string Title, int Capacity, decimal Fee, int RegisteredCount);

/// <summary>Request DTO for POST /api/courses.</summary>
public class CreateCourseRequest
{
    // TODO(ch3a-T2): Title is required, 3 to 200 characters.
    public string Title { get; set; } = "";

    // TODO(ch3a-T2): Capacity is between 1 and 500.
    public int Capacity { get; set; }

    // TODO(ch3a-T2): Fee is between 0 and 100,000,000.
    public decimal Fee { get; set; }
}

/// <summary>Request DTO for PUT /api/courses/{id}.</summary>
public class UpdateCourseRequest
{
    // TODO(ch3a-T2): same rules as CreateCourseRequest.
    public string Title { get; set; } = "";
    public int Capacity { get; set; }
    public decimal Fee { get; set; }
}
