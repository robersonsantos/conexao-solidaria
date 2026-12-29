using ConexaoSolidaria.Contratos.Eventos;
using ConexaoSolidaria.Doacoes.Application.Interfaces;
using MongoDB.Driver;

namespace ConexaoSolidaria.Doacoes.Infrastructure.Auditoria;

public sealed class AuditoriaRepository(IMongoDatabase banco) : IAuditoriaRepository
{
    private readonly IMongoCollection<AuditoriaDoacao> _colecao = banco.GetCollection<AuditoriaDoacao>("auditoria_doacoes");

    public Task SalvarAsync(DoacaoRecebidaEvent evento, DateTimeOffset processadaEm, CancellationToken cancellationToken) =>
        _colecao.ReplaceOneAsync(
            a => a.DoacaoId == evento.DoacaoId,
            new AuditoriaDoacao
            {
                DoacaoId = evento.DoacaoId,
                CampanhaId = evento.CampanhaId,
                DoadorId = evento.DoadorId,
                Valor = evento.Valor,
                RecebidaEm = evento.RecebidaEm.UtcDateTime,
                ProcessadaEm = processadaEm.UtcDateTime
            },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
}
