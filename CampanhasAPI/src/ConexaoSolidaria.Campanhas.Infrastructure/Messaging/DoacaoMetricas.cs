using Prometheus;

namespace ConexaoSolidaria.Campanhas.Infrastructure.Messaging;

/// <summary>Registrada na subida para que a série exista com valor zero antes da primeira doação.</summary>
public sealed class DoacaoMetricas
{
    private readonly Counter _publicadas = Metrics.CreateCounter(
        "conexao_doacoes_publicadas_total",
        "Doações aceitas e confirmadas pelo broker.");

    public void RegistrarPublicacao() => _publicadas.Inc();
}
