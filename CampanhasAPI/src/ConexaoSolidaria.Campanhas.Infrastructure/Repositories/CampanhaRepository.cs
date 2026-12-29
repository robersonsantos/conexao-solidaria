using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Campanhas.Domain.Entities;
using ConexaoSolidaria.Campanhas.Domain.Enums;
using ConexaoSolidaria.Campanhas.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Campanhas.Infrastructure.Repositories;

public sealed class CampanhaRepository(CampanhasDbContext context) : ICampanhaRepository
{
    public async Task<IReadOnlyList<Campanha>> ListarAsync(CancellationToken cancellationToken) =>
        await context.Campanhas
            .AsNoTracking()
            .OrderByDescending(c => c.DataInicio)
            .ThenBy(c => c.Titulo)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CampanhaTransparenciaDto>> ListarAtivasAsync(CancellationToken cancellationToken) =>
        await context.Campanhas
            .Where(c => c.Status == StatusCampanha.Ativa)
            .OrderBy(c => c.Titulo)
            .Select(c => new CampanhaTransparenciaDto(c.Id, c.Titulo, c.MetaFinanceira, c.ValorTotalArrecadado))
            .ToListAsync(cancellationToken);

    public Task<Campanha?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Campanhas.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task AdicionarAsync(Campanha campanha, CancellationToken cancellationToken)
    {
        context.Campanhas.Add(campanha);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task SalvarAlteracoesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}
