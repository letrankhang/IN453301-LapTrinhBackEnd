using System.ComponentModel.DataAnnotations;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembersController : ControllerBase
{
    private readonly IMemberService _members;
    public MembersController(IMemberService members) => _members = members;

    // TODO(ch3a-T5): Ok(await _members.GetAllAsync(page, size)); limit page and size like CoursesController.
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<MemberDto>>> GetAll([FromQuery] int page = 1, [FromQuery] int size = 10)
        => throw new NotImplementedException("TODO(ch3a-T5)");

    // TODO(ch3a-T5): 200 or 404 Problem Details.
    [HttpGet("{id:int}")]
    public Task<ActionResult<MemberDto>> GetById(int id) => throw new NotImplementedException("TODO(ch3a-T5)");

    // TODO(ch3a-T5): 201 with Location (CreatedAtAction) or 409 through this.ToActionResult(...).
    [HttpPost]
    public Task<IActionResult> Create(CreateMemberRequest request) => throw new NotImplementedException("TODO(ch3a-T5)");
}
