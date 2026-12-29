using System.Data.Common;
using ConexaoSolidaria.Identidade.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Identidade.Infrastructure.Extensions;

public static class BancoDeDadosExtensions
{
    private const int MaximoTentativas = 20;
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Aplica as migrations, tentando de novo enquanto o SQL Server não responde ou quando outra réplica
    /// está criando o banco ao mesmo tempo.
    /// </summary>
    public static async Task AplicarMigrationsAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<IdentidadeDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<IdentidadeDbContext>>();

        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                await context.Database.MigrateAsync(cancellationToken);
                logger.LogInformation("Migrations aplicadas.");
                return;
            }
            catch (Exception ex) when (
                ex is DbException or RetryLimitExceededException or TimeoutException && tentativa < MaximoTentativas)
            {
                logger.LogWarning(
                    "Banco indisponível na tentativa {Tentativa} de {MaximoTentativas}: {Erro}",
                    tentativa, MaximoTentativas, (ex is RetryLimitExceededException ? ex.InnerException ?? ex : ex).Message);
                await Task.Delay(Intervalo, cancellationToken);
            }
        }
    }
}
