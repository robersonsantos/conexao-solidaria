using ConexaoSolidaria.Campanhas.Application.DTOs;

namespace ConexaoSolidaria.Campanhas.Application.Interfaces;

public interface ICampanhaService
{
    Task<IReadOnlyList<CampanhaDto>> ListarAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<CampanhaTransparenciaDto>> ListarAtivasAsync(CancellationToken cancellationToken);
    Task<CampanhaDto> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CampanhaDto> CriarAsync(CampanhaEntradaDto dto, CancellationToken cancellationToken);
    Task<CampanhaDto> AtualizarAsync(Guid id, CampanhaEntradaDto dto, CancellationToken cancellationToken);
}
