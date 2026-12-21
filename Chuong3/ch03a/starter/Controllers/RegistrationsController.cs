using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api")]
public class RegistrationsController : ControllerBase
{
    private readonly IRegistrationService _registrations;
    public RegistrationsController(IRegistrationService registrations) => _registrations = registrations;

    // TODO(ch3a-T6): this.ToActionResult(await _registrations.GetByCourseAsync(courseId, status), list => Ok(list)).
    [HttpGet("courses/{courseId:int}/registrations")]
    public Task<IActionResult> GetByCourse(int courseId, [FromQuery] RegistrationStatus? status)
        => throw new NotImplementedException("TODO(ch3a-T6)");

    [HttpPost("courses/{courseId:int}/registrations")]
    public async Task<IActionResult> Register(int courseId, CreateRegistrationRequest request)
        => this.ToActionResult(await _registrations.RegisterAsync(courseId, request.MemberId),
            dto => Created($"/api/registrations/{dto.Id}", dto));

    [HttpPatch("registrations/{id:int}")]
    public async Task<IActionResult> ChangeStatus(int id, UpdateRegistrationStatusRequest request)
        => this.ToActionResult(await _registrations.ChangeStatusAsync(id, request.Status!.Value), dto => Ok(dto));
}
