using EduHub.Api.Domain;
using EduHub.Api.Dtos;

namespace EduHub.Api.Mapping;

public static class MemberMappings
{
    // TODO(ch3a-T2): build a Member from the request: trim the name, trim and lowercase the e-mail.
    public static Member ToEntity(this CreateMemberRequest r) => throw new NotImplementedException("TODO(ch3a-T2)");

    // TODO(ch3a-T2): Member -> MemberDto.
    public static MemberDto ToDto(this Member m) => throw new NotImplementedException("TODO(ch3a-T2)");
}
