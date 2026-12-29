using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Exceptions;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Campanhas.Domain.Regras;
using ConexaoSolidaria.Contratos.Eventos;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Campanhas.Application.Services;

public sealed class DoacaoService(
    ICampanhaRepository campanhaRepository,
    IDoacaoPublisher doacaoPublisher,
    TimeProvider timeProvider,
    ILogger<DoacaoService> logger) : IDoacaoService
{
    public async Task<DoacaoAceitaDto> DoarAsync(DoacaoEntradaDto dto, Guid doadorId, CancellationToken cancellationToken)
    {
        var valor = dto.ValorDoacao!.Value;
        ValorMonetario.Garantir(valor, "O valor da doação");

        var campanha = await campanhaRepository.ObterPorIdAsync(dto.IdCampanha!.Value, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Campanha não encontrada.");

        var agora = timeProvider.GetUtcNow();
        campanha.GarantirQueAceitaDoacoes(agora);

        var evento = new DoacaoRecebidaEvent(Guid.NewGuid(), campanha.Id, doadorId, valor, agora);
        await doacaoPublisher.PublicarAsync(evento, cancellationToken);
        logger.LogInformation("Doação {DoacaoId} publicada para a campanha {CampanhaId}.", evento.DoacaoId, evento.CampanhaId);

        return new DoacaoAceitaDto(evento.DoacaoId, evento.CampanhaId, evento.Valor, evento.RecebidaEm);
    }
}
