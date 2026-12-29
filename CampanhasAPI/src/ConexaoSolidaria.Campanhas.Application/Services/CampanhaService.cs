using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Exceptions;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Campanhas.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Campanhas.Application.Services;

public sealed class CampanhaService(
    ICampanhaRepository campanhaRepository,
    TimeProvider timeProvider,
    ILogger<CampanhaService> logger) : ICampanhaService
{
    public async Task<IReadOnlyList<CampanhaDto>> ListarAsync(CancellationToken cancellationToken)
    {
        var campanhas = await campanhaRepository.ListarAsync(cancellationToken);
        return campanhas.Select(ParaDto).ToList();
    }

    public Task<IReadOnlyList<CampanhaTransparenciaDto>> ListarAtivasAsync(CancellationToken cancellationToken) =>
        campanhaRepository.ListarAtivasAsync(cancellationToken);

    public async Task<CampanhaDto> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        ParaDto(await BuscarAsync(id, cancellationToken));

    public async Task<CampanhaDto> CriarAsync(CampanhaEntradaDto dto, CancellationToken cancellationToken)
    {
        var campanha = Campanha.Criar(
            dto.Titulo!,
            dto.Descricao!,
            dto.DataInicio!.Value,
            dto.DataFim!.Value,
            dto.MetaFinanceira!.Value,
            dto.Status!.Value,
            timeProvider.GetUtcNow());

        await campanhaRepository.AdicionarAsync(campanha, cancellationToken);
        logger.LogInformation("Campanha {CampanhaId} criada com status {Status}.", campanha.Id, campanha.Status);

        return ParaDto(campanha);
    }

    public async Task<CampanhaDto> AtualizarAsync(Guid id, CampanhaEntradaDto dto, CancellationToken cancellationToken)
    {
        var campanha = await BuscarAsync(id, cancellationToken);

        campanha.Atualizar(
            dto.Titulo!,
            dto.Descricao!,
            dto.DataInicio!.Value,
            dto.DataFim!.Value,
            dto.MetaFinanceira!.Value,
            dto.Status!.Value,
            timeProvider.GetUtcNow());

        await campanhaRepository.SalvarAlteracoesAsync(cancellationToken);
        logger.LogInformation("Campanha {CampanhaId} atualizada; status {Status}.", campanha.Id, campanha.Status);

        return ParaDto(campanha);
    }

    private async Task<Campanha> BuscarAsync(Guid id, CancellationToken cancellationToken) =>
        await campanhaRepository.ObterPorIdAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Campanha não encontrada.");

    private static CampanhaDto ParaDto(Campanha campanha) =>
        new(campanha.Id, campanha.Titulo, campanha.Descricao, campanha.DataInicio, campanha.DataFim,
            campanha.MetaFinanceira, campanha.Status, campanha.ValorTotalArrecadado);
}
