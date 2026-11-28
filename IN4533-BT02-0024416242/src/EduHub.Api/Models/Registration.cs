namespace EduHub.Api.Models;

public record RegistrationDto(int Id, int MemberId, int CourseId, string Status);

public record CreateRegistrationRequest(int? MemberId);

public record UpdateStatusRequest(string? Status);
