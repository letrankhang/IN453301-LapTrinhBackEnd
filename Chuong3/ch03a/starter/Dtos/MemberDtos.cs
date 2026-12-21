using System.ComponentModel.DataAnnotations;

namespace EduHub.Api.Dtos;

public record MemberDto(int Id, string FullName, string Email);

public class CreateMemberRequest
{
    // TODO(ch3a-T2): FullName is required, 2 to 100 characters.
    public string FullName { get; set; } = "";

    // TODO(ch3a-T2): Email is required, a valid e-mail address, at most 150 characters.
    public string Email { get; set; } = "";
}
