using ConexaoSolidaria.Contratos.Eventos;
using ConexaoSolidaria.Doacoes.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Doacoes.Application.Services;

public sealed class ProcessadorDeDoacoes(
    IDoacaoRepository doacoes,
    IAuditoriaRepository auditoria,
    IDoacaoMetricas metricas,
    TimeProvider relogio,
    ILogger<ProcessadorDeDoacoes> logger) : IProcessadorDeDoacoes
{
    public async Task<bool> ProcessarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken)
    {
        var registro = await doacoes.RegistrarAsync(evento, relogio.GetUtcNow(), cancellationToken);

        // Medido logo após o commit: se a auditoria falhar, a nova tentativa já encontrará a doação somada.
        if (registro.Nova)
            metricas.RegistrarSucesso(evento.Valor);

        // Refeita também nas duplicadas, para completar a auditoria que tenha falhado após o commit.
        await auditoria.SalvarAsync(evento, registro.ProcessadaEm, cancellationToken);

        logger.LogInformation(
            "Doação {DoacaoId} da campanha {CampanhaId}: {Resultado}",
            evento.DoacaoId, evento.CampanhaId, registro.Nova ? "somada" : "já processada, total mantido");

        return registro.Nova;
    }
}
