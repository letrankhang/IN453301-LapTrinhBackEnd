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

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MemberDto>>> GetAll(
        [FromQuery, Range(1, 10_000)] int page = 1, [FromQuery, Range(1, 100)] int size = 10)
        => Ok(await _members.GetAllAsync(page, size));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MemberDto>> GetById(int id)
    {
        var member = await _members.GetAsync(id);
        return member is null
            ? Problem(title: "Not Found", detail: $"Member {id} was not found.", statusCode: StatusCodes.Status404NotFound)
            : Ok(member);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateMemberRequest request)
        => this.ToActionResult(await _members.CreateAsync(request),
            dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
}
