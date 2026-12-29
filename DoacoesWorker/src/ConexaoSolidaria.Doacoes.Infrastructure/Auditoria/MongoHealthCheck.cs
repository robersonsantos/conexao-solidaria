using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ConexaoSolidaria.Doacoes.Infrastructure.Auditoria;

public sealed class MongoHealthCheck(IMongoDatabase banco) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            await banco.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: limite.Token);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, $"MongoDB inacessível: {ex.GetType().Name}");
        }
    }
}
