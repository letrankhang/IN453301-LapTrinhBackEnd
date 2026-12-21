using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Dtos;

namespace EduHub.Api.Mapping;

/// <summary>Entity and DTO conversions for courses (manual mapping, see section 3.9).</summary>
public static class CourseMappings
{
    // TODO(ch3a-T2): build a Course from the request (trim the title).
    public static Course ToEntity(this CreateCourseRequest r) => throw new NotImplementedException("TODO(ch3a-T2)");

    // TODO(ch3a-T2): copy the request fields onto an existing tracked entity (trim the title).
    public static void ApplyTo(this UpdateCourseRequest r, Course entity) => throw new NotImplementedException("TODO(ch3a-T2)");

    // TODO(ch3a-T2): Course -> CourseDto.
    public static CourseDto ToDto(this Course c) => throw new NotImplementedException("TODO(ch3a-T2)");

    // TODO(ch3a-T2): CourseSummary -> CourseDetailDto.
    public static CourseDetailDto ToDto(this CourseSummary s) => throw new NotImplementedException("TODO(ch3a-T2)");
}
