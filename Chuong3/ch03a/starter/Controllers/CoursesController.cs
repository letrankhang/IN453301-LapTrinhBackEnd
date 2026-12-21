using System.ComponentModel.DataAnnotations;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courses;
    public CoursesController(ICourseService courses) => _courses = courses;

    // TODO(ch3a-T6): add [Range(1, 10_000)] to page and [Range(1, 100)] to size (bad values give 400), call
    //   _courses.GetAllAsync and return Ok(list). Add [ProducesResponseType] for every status this action can return.
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<CourseDetailDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int size = 10)
        => throw new NotImplementedException("TODO(ch3a-T6)");

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseDetailDto>> GetById(int id)
    {
        var course = await _courses.GetAsync(id);
        return course is null
            ? Problem(title: "Not Found", detail: $"Course {id} was not found.", statusCode: StatusCodes.Status404NotFound)
            : Ok(course);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCourseRequest request)
        => this.ToActionResult(await _courses.CreateAsync(request),
            dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateCourseRequest request)
        => this.ToActionResult(await _courses.UpdateAsync(id, request), dto => Ok(dto));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
        => this.ToActionResult(await _courses.DeleteAsync(id), _ => NoContent());
}
