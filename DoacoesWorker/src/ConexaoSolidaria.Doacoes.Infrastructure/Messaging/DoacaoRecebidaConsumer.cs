using ConexaoSolidaria.Contratos.Eventos;
using ConexaoSolidaria.Doacoes.Application.Interfaces;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Doacoes.Infrastructure.Messaging;

public sealed class DoacaoRecebidaConsumer(
    IProcessadorDeDoacoes processador,
    IDoacaoMetricas metricas,
    ILogger<DoacaoRecebidaConsumer> logger) : IConsumer<DoacaoRecebidaEvent>
{
    /// <summary>Esperas entre as tentativas. Esgotadas, o MassTransit move a mensagem para a fila de erro.</summary>
    public static readonly TimeSpan[] Intervalos = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];

    public async Task Consume(ConsumeContext<DoacaoRecebidaEvent> context)
    {
        var tentativa = context.GetRetryAttempt();

        try
        {
            var nova = await processador.ProcessarAsync(context.Message, context.CancellationToken);

            // Em uma nova tentativa, "já processada" é só a continuação da mesma entrega.
            if (!nova && tentativa == 0)
                metricas.RegistrarDuplicada();
        }
        catch (Exception ex) when (!context.CancellationToken.IsCancellationRequested)
        {
            if (tentativa >= Intervalos.Length)
            {
                metricas.RegistrarErro();
                logger.LogError(ex, "Doação {DoacaoId}: tentativas esgotadas, mensagem enviada à fila de erro", context.Message.DoacaoId);
            }
            else
            {
                logger.LogWarning(
                    "Doação {DoacaoId}: tentativa {Tentativa} falhou ({Erro})",
                    context.Message.DoacaoId, tentativa + 1, ex.GetType().Name);
            }

            throw;
        }
    }
}
