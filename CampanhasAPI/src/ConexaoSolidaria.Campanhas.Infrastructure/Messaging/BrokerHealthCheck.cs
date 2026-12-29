using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace ConexaoSolidaria.Campanhas.Infrastructure.Messaging;

/// <summary>
/// Mantém uma conexão própria com o broker. O check do MassTransit não serve aqui: em um bus que só publica,
/// sem receive endpoint, ele continua Healthy mesmo com o RabbitMQ parado.
/// </summary>
public sealed class BrokerHealthCheck(string host, string usuario, string senha) : IHealthCheck, IAsyncDisposable
{
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(3);

    private readonly ConnectionFactory _fabrica = new()
    {
        HostName = host,
        UserName = usuario,
        Password = senha,
        AutomaticRecoveryEnabled = false,
        RequestedHeartbeat = TimeSpan.FromSeconds(10)
    };

    private readonly SemaphoreSlim _acesso = new(1, 1);
    private IConnection? _conexao;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(Limite);

        try
        {
            await _acesso.WaitAsync(limite.Token);
            try
            {
                if (_conexao is not { IsOpen: true })
                {
                    await DescartarConexaoAsync();
                    _conexao = await _fabrica.CreateConnectionAsync("campanhas-api-health", limite.Token);
                }

                return HealthCheckResult.Healthy();
            }
            finally
            {
                _acesso.Release();
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, $"RabbitMQ inacessível: {ex.Message}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DescartarConexaoAsync();
        _acesso.Dispose();
    }

    private async Task DescartarConexaoAsync()
    {
        var conexao = _conexao;
        _conexao = null;

        if (conexao is not null)
            await conexao.DisposeAsync();
    }
}
