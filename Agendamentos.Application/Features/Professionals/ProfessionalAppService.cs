using Agendamentos.Application.Abstractions;
using Agendamentos.Application.Common;
using Agendamentos.Application.Exceptions;
using Agendamentos.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Agendamentos.Application.Features.Professionals;

public interface IProfessionalAppService
{
    Task<ProfessionalResponse> CreateAsync(CreateProfessionalRequest request, CancellationToken ct);
    Task<PagedResult<ProfessionalResponse>> ListAsync(int page, int pageSize, bool onlyActive, CancellationToken ct);
    Task<ProfessionalResponse> GetByIdAsync(Guid id, CancellationToken ct);
    Task DeactivateAsync(Guid id, CancellationToken ct);
}

public class ProfessionalAppService(IAppDbContext db, IValidator<CreateProfessionalRequest> validator)
    : IProfessionalAppService
{
    public async Task<ProfessionalResponse> CreateAsync(CreateProfessionalRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var professional = Professional.Create(request.Name);
        db.Professionals.Add(professional);
        await db.SaveChangesAsync(ct);

        return ToResponse(professional);
    }

    public async Task<PagedResult<ProfessionalResponse>> ListAsync(
        int page, int pageSize, bool onlyActive, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Professionals.AsNoTracking();
        if (onlyActive)
            query = query.Where(p => p.IsActive);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProfessionalResponse(p.Id, p.Name, p.IsActive))
            .ToListAsync(ct);

        return new PagedResult<ProfessionalResponse>(items, page, pageSize, total);
    }

    public async Task<ProfessionalResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var professional = await db.Professionals.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException("Profissional não encontrado.");
        return ToResponse(professional);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var professional = await db.Professionals.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException("Profissional não encontrado.");

        professional.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    private static ProfessionalResponse ToResponse(Professional p) => new(p.Id, p.Name, p.IsActive);
}