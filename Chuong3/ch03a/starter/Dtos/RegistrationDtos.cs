using System.ComponentModel.DataAnnotations;
using EduHub.Api.Domain;

namespace EduHub.Api.Dtos;

public record RegistrationDto(
    int Id, int MemberId, string MemberName, int CourseId, RegistrationStatus Status, DateTime RegisteredAt);

public class CreateRegistrationRequest
{
    // TODO(ch3a-T2): MemberId must be a positive integer.
    public int MemberId { get; set; }
}

public class UpdateRegistrationStatusRequest
{
    // TODO(ch3a-T2): a missing status must be rejected with 400. Hint: a non-nullable enum silently
    //   becomes Pending (its default), so make the property nullable and mark it [Required].
    public RegistrationStatus? Status { get; set; }
}
