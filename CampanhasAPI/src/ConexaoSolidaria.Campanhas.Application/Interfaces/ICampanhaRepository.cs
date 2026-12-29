using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Domain.Entities;

namespace ConexaoSolidaria.Campanhas.Application.Interfaces;

public interface ICampanhaRepository
{
    Task<IReadOnlyList<Campanha>> ListarAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<CampanhaTransparenciaDto>> ListarAtivasAsync(CancellationToken cancellationToken);
    Task<Campanha?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
    Task AdicionarAsync(Campanha campanha, CancellationToken cancellationToken);

    /// <summary>Grava as alterações de uma campanha obtida por <see cref="ObterPorIdAsync"/>.</summary>
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken);
}
