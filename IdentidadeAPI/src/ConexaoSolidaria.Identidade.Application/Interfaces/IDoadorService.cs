using ConexaoSolidaria.Identidade.Application.DTOs;

namespace ConexaoSolidaria.Identidade.Application.Interfaces;

public interface IDoadorService
{
    Task<DoadorResponseDto> CadastrarAsync(DoadorNovoDto dto, CancellationToken cancellationToken);
    Task<DoadorResponseDto?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken);
}
