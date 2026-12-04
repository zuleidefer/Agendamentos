using Agendamentos.Domain.Enums;

namespace Agendamentos.Application.Features.Appointments;

public record CreateAppointmentRequest(Guid CustomerId, Guid ProfessionalId, Guid ServiceId, DateTime StartsAt);

public record AppointmentResponse(
    Guid Id, Guid CustomerId, Guid ProfessionalId, Guid ServiceId,
    DateTime StartsAt, DateTime EndsAt, AppointmentStatus Status, DateTime? CancelledAt);