using ConexaoSolidaria.Campanhas.Application.Exceptions;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Contratos.Eventos;
using MassTransit;

namespace ConexaoSolidaria.Campanhas.Infrastructure.Messaging;

public sealed class DoacaoPublisher(IPublishEndpoint publishEndpoint, DoacaoMetricas metricas) : IDoacaoPublisher
{
    private static readonly TimeSpan LimiteDePublicacao = TimeSpan.FromSeconds(5);

    public async Task PublicarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken)
    {
        // Sem limite, o Publish do MassTransit espera indefinidamente a reconexão com o broker. O WaitAsync é
        // necessário porque, com a conexão congelada, há trechos do transporte que não observam o cancelamento.
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(LimiteDePublicacao);

        try
        {
            await publishEndpoint.Publish(evento, limite.Token).WaitAsync(limite.Token);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MensageriaIndisponivelException(ex);
        }

        metricas.RegistrarPublicacao();
    }
}
