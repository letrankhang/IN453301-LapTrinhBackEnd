using System.ComponentModel.DataAnnotations;
using EduHub.Api.Caching;
using EduHub.Api.Dtos;
using EduHub.Api.Security;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courses;
    private readonly IOutputCacheStore _outputCache;

    public CoursesController(ICourseService courses, IOutputCacheStore outputCache)
    {
        _courses = courses;
        _outputCache = outputCache;
    }

    /// <summary>Id and title of every course. Cached on the server (Output Cache, tag "courses") and by the browser (Cache-Control).</summary>
    [HttpGet("catalog")]
    [OutputCache(PolicyName = CachePolicies.Catalog)]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any)]   // Cache-Control: public,max-age=30
    [ProducesResponseType<IReadOnlyList<CatalogItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogItemDto>>> Catalog()
        => Ok(await _courses.GetCatalogAsync());

    /// <summary>List courses (search by title, paged) with the number of active registrations.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CourseDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<CourseDetailDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery, Range(1, 10_000)] int page = 1,
        [FromQuery, Range(1, 100)] int size = 10)
        => Ok(await _courses.GetAllAsync(search, page, size));

    [HttpGet("{id:int}")]
    [ProducesResponseType<CourseDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetailDto>> GetById(int id)
    {
        var dto = await _courses.GetAsync(id);
        return dto is null
            ? Problem(title: "Not Found", detail: $"Course {id} does not exist.", statusCode: StatusCodes.Status404NotFound)
            : Ok(dto);
    }

    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [HttpPost]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<CourseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCourseRequest request, CancellationToken ct)
    {
        var result = await _courses.CreateAsync(request);   // 400 is automatic when the DTO is invalid
        await EvictCatalogAsync(result, ct);
        return this.ToActionResult(result,
            dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
    }

    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [HttpPut("{id:int}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateCourseRequest request, CancellationToken ct)
    {
        var result = await _courses.UpdateAsync(id, request);
        await EvictCatalogAsync(result, ct);
        return this.ToActionResult(result, dto => Ok(dto));
    }

    [Authorize(Policy = AuthPolicies.CanDeleteCourses)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _courses.DeleteAsync(id);
        await EvictCatalogAsync(result, ct);
        return this.ToActionResult(result, _ => NoContent());
    }

    /// <summary>Drops the cached catalog after a successful write, so the next read shows the change.</summary>
    private async Task EvictCatalogAsync<T>(ServiceResult<T> result, CancellationToken ct)
    {
        if (result.Error == ErrorKind.None)
            await _outputCache.EvictByTagAsync(CachePolicies.CoursesTag, ct);
    }
}
