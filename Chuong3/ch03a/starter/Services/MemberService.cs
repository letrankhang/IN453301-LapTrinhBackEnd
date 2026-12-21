using EduHub.Api.Data;
using EduHub.Api.Dtos;
using EduHub.Api.Mapping;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Api.Services;

public class MemberService : IMemberService
{
    private readonly AppDbContext _db;
    public MemberService(AppDbContext db) => _db = db;

    // TODO(ch3a-T5): AsNoTracking, OrderBy FullName, Skip/Take, Select to MemberDto.
    public Task<IReadOnlyList<MemberDto>> GetAllAsync(int page, int size) => throw new NotImplementedException("TODO(ch3a-T5)");

    // TODO(ch3a-T5): Select to MemberDto; null when not found.
    public Task<MemberDto?> GetAsync(int id) => throw new NotImplementedException("TODO(ch3a-T5)");

    // TODO(ch3a-T5): Conflict when the e-mail is already used (compare the normalised e-mail from ToEntity);
    //   otherwise Add, SaveChangesAsync and return Ok(entity.ToDto()).
    public Task<ServiceResult<MemberDto>> CreateAsync(CreateMemberRequest request) => throw new NotImplementedException("TODO(ch3a-T5)");
}
