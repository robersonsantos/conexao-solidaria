using ConexaoSolidaria.Campanhas.Domain.Enums;
using ConexaoSolidaria.Campanhas.Domain.Exceptions;
using ConexaoSolidaria.Campanhas.Domain.Regras;

namespace ConexaoSolidaria.Campanhas.Domain.Entities;

public sealed class Campanha
{
    public const int TamanhoMaximoTitulo = 150;
    public const int TamanhoMaximoDescricao = 2000;

    private Campanha() { }

    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Descricao { get; private set; } = string.Empty;
    public DateTimeOffset DataInicio { get; private set; }
    public DateTimeOffset DataFim { get; private set; }
    public decimal MetaFinanceira { get; private set; }
    public StatusCampanha Status { get; private set; }

    /// <summary>Somado exclusivamente pelo DoacoesWorker, direto no banco.</summary>
    public decimal ValorTotalArrecadado { get; private set; }

    public static Campanha Criar(
        string titulo,
        string descricao,
        DateTimeOffset dataInicio,
        DateTimeOffset dataFim,
        decimal metaFinanceira,
        StatusCampanha status,
        DateTimeOffset agora)
    {
        GarantirDataFimFutura(dataFim, agora);

        var campanha = new Campanha { Id = Guid.NewGuid() };
        campanha.Preencher(titulo, descricao, dataInicio, dataFim, metaFinanceira, status);
        return campanha;
    }

    public void Atualizar(
        string titulo,
        string descricao,
        DateTimeOffset dataInicio,
        DateTimeOffset dataFim,
        decimal metaFinanceira,
        StatusCampanha status,
        DateTimeOffset agora)
    {
        // Uma campanha vencida ainda precisa poder ser concluída ou cancelada sem mexer na data.
        if (dataFim != DataFim)
            GarantirDataFimFutura(dataFim, agora);

        Preencher(titulo, descricao, dataInicio, dataFim, metaFinanceira, status);
    }

    public void GarantirQueAceitaDoacoes(DateTimeOffset agora)
    {
        if (Status == StatusCampanha.Concluida)
            throw new CampanhaIndisponivelException("A campanha já foi concluída e não aceita novas doações.");

        if (Status == StatusCampanha.Cancelada)
            throw new CampanhaIndisponivelException("A campanha foi cancelada e não aceita doações.");

        if (agora < DataInicio)
            throw new CampanhaIndisponivelException("A campanha ainda não começou.");

        if (agora >= DataFim)
            throw new CampanhaIndisponivelException("O prazo da campanha já terminou.");
    }

    private void Preencher(
        string titulo,
        string descricao,
        DateTimeOffset dataInicio,
        DateTimeOffset dataFim,
        decimal metaFinanceira,
        StatusCampanha status)
    {
        titulo = NormalizarTexto(titulo, TamanhoMaximoTitulo, "O título");
        descricao = NormalizarTexto(descricao, TamanhoMaximoDescricao, "A descrição");

        if (dataFim <= dataInicio)
            throw new RegraDeNegocioException("A data de fim deve ser posterior à data de início.");

        ValorMonetario.Garantir(metaFinanceira, "A meta financeira");

        if (!Enum.IsDefined(status))
            throw new RegraDeNegocioException("O status deve ser Ativa, Concluida ou Cancelada.");

        Titulo = titulo;
        Descricao = descricao;
        DataInicio = dataInicio;
        DataFim = dataFim;
        MetaFinanceira = metaFinanceira;
        Status = status;
    }

    private static void GarantirDataFimFutura(DateTimeOffset dataFim, DateTimeOffset agora)
    {
        if (dataFim <= agora)
            throw new RegraDeNegocioException("A data de fim deve estar no futuro.");
    }

    private static string NormalizarTexto(string texto, int tamanhoMaximo, string campo)
    {
        if (string.IsNullOrWhiteSpace(texto))
            throw new RegraDeNegocioException($"{campo} não pode ficar em branco.");

        texto = texto.Trim();

        if (texto.Length > tamanhoMaximo)
            throw new RegraDeNegocioException($"{campo} deve ter no máximo {tamanhoMaximo} caracteres.");

        return texto;
    }
}
