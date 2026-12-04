namespace Agendamentos.Application.Features.Professionals;

public record CreateProfessionalRequest(string Name);
public record ProfessionalResponse(Guid Id, string Name, bool IsActive);