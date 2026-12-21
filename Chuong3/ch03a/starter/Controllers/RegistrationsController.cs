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

    // TODO(ch3a-T5): 201 Created with Location "/api/registrations/{id}", or 404 / 409 through this.ToActionResult(...).
    [HttpPost("courses/{courseId:int}/registrations")]
    public Task<IActionResult> Register(int courseId, CreateRegistrationRequest request)
        => throw new NotImplementedException("TODO(ch3a-T5)");

    // TODO(ch3a-T5): 200 with the updated registration, or 404 / 409. request.Status is never null here
    //   once the DTO validation of T2 is in place (use request.Status!.Value).
    [HttpPatch("registrations/{id:int}")]
    public Task<IActionResult> ChangeStatus(int id, UpdateRegistrationStatusRequest request)
        => throw new NotImplementedException("TODO(ch3a-T5)");
}
