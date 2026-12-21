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

    // TODO(ch3a-T4): 200 with the DTO, or a 404 Problem Details when GetAsync returns null
    //   (Problem(title: "Not Found", detail: ..., statusCode: StatusCodes.Status404NotFound)).
    [HttpGet("{id:int}")]
    public Task<ActionResult<CourseDetailDto>> GetById(int id) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): 201 with a Location header: this.ToActionResult(result, dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto)).
    [HttpPost]
    public Task<IActionResult> Create(CreateCourseRequest request) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): 200 with the updated course, or 404 / 409 through this.ToActionResult(...).
    [HttpPut("{id:int}")]
    public Task<IActionResult> Update(int id, UpdateCourseRequest request) => throw new NotImplementedException("TODO(ch3a-T4)");

    // TODO(ch3a-T4): 204 No Content, or 404 / 409 through this.ToActionResult(...).
    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete(int id) => throw new NotImplementedException("TODO(ch3a-T4)");
}
