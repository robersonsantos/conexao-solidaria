using ConexaoSolidaria.Campanhas.Application.DTOs;

namespace ConexaoSolidaria.Campanhas.Application.Interfaces;

public interface IDoacaoService
{
    Task<DoacaoAceitaDto> DoarAsync(DoacaoEntradaDto dto, Guid doadorId, CancellationToken cancellationToken);
}
