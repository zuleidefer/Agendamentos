using Agendamentos.Application.Abstractions;
using Agendamentos.Application.Common;
using Agendamentos.Application.Exceptions;
using Agendamentos.Domain.Entities;
using Agendamentos.Domain.Enums;
using Agendamentos.Domain.Exceptions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Agendamentos.Application.Features.Appointments;

public interface IAppointmentAppService
{
    Task<AppointmentResponse> CreateAsync(CreateAppointmentRequest request, CancellationToken ct);
    Task<AppointmentResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PagedResult<AppointmentResponse>> ListAsync(
        Guid? customerId, Guid? professionalId, AppointmentStatus? status,
        int page, int pageSize, CancellationToken ct);
    Task CancelAsync(Guid id, bool isAdmin, CancellationToken ct);
}

public class AppointmentAppService(
    IAppDbContext db,
    IValidator<CreateAppointmentRequest> validator,
    TimeProvider clock) : IAppointmentAppService
{
    public async Task<AppointmentResponse> CreateAsync(CreateAppointmentRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var service = await db.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId, ct)
            ?? throw new NotFoundException("Serviço não encontrado.");

        var professional = await db.Professionals.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.ProfessionalId, ct)
            ?? throw new NotFoundException("Profissional não encontrado.");

        if (!professional.IsActive)
            throw new DomainException("O profissional está inativo.");

        var customerExists = await db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct);
        if (!customerExists)
            throw new NotFoundException("Cliente não encontrado.");

        // As regras de data (passado, UTC) e o cálculo do EndsAt vivem no Domain
        var appointment = Appointment.Create(
            request.CustomerId, request.ProfessionalId, service,
            request.StartsAt, clock.GetUtcNow().UtcDateTime);

        // Regra de sobreposição: início < fim do outro E fim > início do outro
        var hasConflict = await db.Appointments.AnyAsync(a =>
            a.ProfessionalId == appointment.ProfessionalId
            && a.Status == AppointmentStatus.Scheduled
            && a.StartsAt < appointment.EndsAt
            && a.EndsAt > appointment.StartsAt, ct);

        if (hasConflict)
            throw new ConflictException("O profissional já possui um agendamento nesse horário.");

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);

        return ToResponse(appointment);
    }

    public async Task<AppointmentResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var appointment = await db.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Agendamento não encontrado.");
        return ToResponse(appointment);
    }

    public async Task<PagedResult<AppointmentResponse>> ListAsync(
        Guid? customerId, Guid? professionalId, AppointmentStatus? status,
        int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Appointments.AsNoTracking();
        if (customerId.HasValue) query = query.Where(a => a.CustomerId == customerId);
        if (professionalId.HasValue) query = query.Where(a => a.ProfessionalId == professionalId);
        if (status.HasValue) query = query.Where(a => a.Status == status);

        var total = await query.CountAsync(ct);
        var entities = await query
            .OrderBy(a => a.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<AppointmentResponse>(
            entities.Select(ToResponse).ToList(), page, pageSize, total);
    }

    public async Task CancelAsync(Guid id, bool isAdmin, CancellationToken ct)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Agendamento não encontrado.");

        appointment.Cancel(clock.GetUtcNow().UtcDateTime, isAdmin);
        await db.SaveChangesAsync(ct);
    }

    private static AppointmentResponse ToResponse(Appointment a) => new(
        a.Id, a.CustomerId, a.ProfessionalId, a.ServiceId,
        a.StartsAt, a.EndsAt, a.Status, a.CancelledAt);
}