using System.Data;
using ConexaoSolidaria.Campanhas.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Campanhas.API.Extensions;

public static class DatabaseExtensions
{
    private static readonly TimeSpan PrazoTotal = TimeSpan.FromMinutes(4);
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan EsperaPelaTrava = TimeSpan.FromMinutes(2);

    /// <summary>Insiste porque o SQL Server pode ainda estar subindo.</summary>
    public static async Task AplicarMigrationsAsync(this WebApplication app)
    {
        var cancellationToken = app.Lifetime.ApplicationStopping;
        var relogio = app.Services.GetRequiredService<TimeProvider>();
        var inicio = relogio.GetTimestamp();

        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var banco = scope.ServiceProvider.GetRequiredService<CampanhasDbContext>().Database;

                await using var trava = await ObterTravaAsync(banco.GetConnectionString()!, cancellationToken);
                await banco.MigrateAsync(cancellationToken);

                app.Logger.LogInformation("Migrations aplicadas na tentativa {Tentativa}.", tentativa);
                return;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested && relogio.GetElapsedTime(inicio) < PrazoTotal)
            {
                app.Logger.LogWarning("Banco indisponível na tentativa {Tentativa}: {Motivo}", tentativa, ex.Message);
                await Task.Delay(Intervalo, relogio, cancellationToken);
            }
        }
    }

    /// <summary>
    /// O lock do próprio EF fica dentro do banco e não protege a criação dele: duas réplicas criando o banco ao mesmo
    /// tempo se bloqueiam até o timeout. Esta trava fica no master e é liberada quando a conexão fecha (sem pool).
    /// </summary>
    private static async Task<SqlConnection> ObterTravaAsync(string connectionString, CancellationToken cancellationToken)
    {
        var conexao = new SqlConnection(new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master",
            Pooling = false
        }.ConnectionString);

        try
        {
            await conexao.OpenAsync(cancellationToken);

            await using var comando = conexao.CreateCommand();
            comando.CommandType = CommandType.StoredProcedure;
            comando.CommandText = "sp_getapplock";
            comando.CommandTimeout = (int)EsperaPelaTrava.TotalSeconds + 10;
            comando.Parameters.AddWithValue("@Resource", "ConexaoSolidaria_Campanhas_Migrations");
            comando.Parameters.AddWithValue("@LockMode", "Exclusive");
            comando.Parameters.AddWithValue("@LockOwner", "Session");
            comando.Parameters.AddWithValue("@LockTimeout", (int)EsperaPelaTrava.TotalMilliseconds);
            var retorno = comando.Parameters.Add("@Retorno", SqlDbType.Int);
            retorno.Direction = ParameterDirection.ReturnValue;

            await comando.ExecuteNonQueryAsync(cancellationToken);

            if ((int)retorno.Value < 0)
                throw new TimeoutException("Outra réplica ainda está aplicando as migrations.");

            return conexao;
        }
        catch
        {
            await conexao.DisposeAsync();
            throw;
        }
    }
}
