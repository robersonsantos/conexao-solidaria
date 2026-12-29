using ConexaoSolidaria.Doacoes.Application.Interfaces;
using Prometheus;

namespace ConexaoSolidaria.Doacoes.Infrastructure.Messaging;

/// <summary>As séries são criadas na subida para existirem com valor zero antes da primeira doação.</summary>
public sealed class DoacaoMetricas : IDoacaoMetricas
{
    private readonly Counter.Child _sucesso;
    private readonly Counter.Child _duplicada;
    private readonly Counter.Child _erro;

    private readonly Counter _valor = Metrics.CreateCounter(
        "conexao_valor_arrecadado_reais_total",
        "Valor em reais das doações somadas às campanhas.");

    public DoacaoMetricas()
    {
        var processadas = Metrics.CreateCounter(
            "conexao_doacoes_processadas_total",
            "Doações consumidas da fila, por resultado.",
            "resultado");

        _sucesso = processadas.WithLabels("sucesso");
        _duplicada = processadas.WithLabels("duplicada");
        _erro = processadas.WithLabels("erro");
    }

    public void RegistrarSucesso(decimal valor)
    {
        _sucesso.Inc();
        _valor.Inc((double)valor);
    }

    public void RegistrarDuplicada() => _duplicada.Inc();

    public void RegistrarErro() => _erro.Inc();
}
