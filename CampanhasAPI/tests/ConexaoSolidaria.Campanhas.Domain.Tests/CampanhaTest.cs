using ConexaoSolidaria.Campanhas.Domain.Entities;
using ConexaoSolidaria.Campanhas.Domain.Enums;
using ConexaoSolidaria.Campanhas.Domain.Exceptions;
using NUnit.Framework;

namespace ConexaoSolidaria.Campanhas.Domain.Tests;

[TestFixture]
public class CampanhaTest
{
    private static readonly DateTimeOffset Agora = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void Criar_ComDataFimNoPassadoOuAgora_DeveRecusar()
    {
        Assert.Throws<RegraDeNegocioException>(() => Criar(inicio: Agora.AddDays(-10), fim: Agora.AddDays(-1)));
        Assert.Throws<RegraDeNegocioException>(() => Criar(inicio: Agora.AddDays(-10), fim: Agora));
    }

    [Test]
    public void Criar_ComDataFimAntesDoInicio_DeveRecusar() =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(inicio: Agora.AddDays(10), fim: Agora.AddDays(5)));

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("10.001")]
    [TestCase("1000000000")]
    public void Criar_ComMetaInvalida_DeveRecusar(string meta) =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(meta: decimal.Parse(meta, System.Globalization.CultureInfo.InvariantCulture)));

    [Test]
    public void Criar_ComStatusForaDoEnum_DeveRecusar() =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(status: (StatusCampanha)99));

    [Test]
    public void Atualizar_CampanhaVencidaMantendoADataFim_DevePermitirConcluir()
    {
        var campanha = Criar(fim: Agora.AddDays(5));

        Atualizar(campanha, campanha.DataFim, StatusCampanha.Concluida, agora: Agora.AddDays(30));

        Assert.That(campanha.Status, Is.EqualTo(StatusCampanha.Concluida));
    }

    [Test]
    public void Atualizar_TrocandoADataFimParaOPassado_DeveRecusarSemAlterarACampanha()
    {
        var campanha = Criar(fim: Agora.AddDays(5));

        Assert.Throws<RegraDeNegocioException>(() =>
            Atualizar(campanha, Agora.AddDays(6), StatusCampanha.Concluida, agora: Agora.AddDays(30)));

        Assert.That(campanha.Status, Is.EqualTo(StatusCampanha.Ativa));
        Assert.That(campanha.DataFim, Is.EqualTo(Agora.AddDays(5)));
    }

    [TestCase(StatusCampanha.Concluida)]
    [TestCase(StatusCampanha.Cancelada)]
    public void GarantirQueAceitaDoacoes_ComCampanhaEncerrada_DeveRecusar(StatusCampanha status) =>
        Assert.Throws<CampanhaIndisponivelException>(() => Criar(status: status).GarantirQueAceitaDoacoes(Agora));

    [Test]
    public void GarantirQueAceitaDoacoes_DeveRespeitarOPeriodoDaCampanha()
    {
        var campanha = Criar(inicio: Agora, fim: Agora.AddDays(5));

        Assert.DoesNotThrow(() => campanha.GarantirQueAceitaDoacoes(Agora));
        Assert.Throws<CampanhaIndisponivelException>(() => campanha.GarantirQueAceitaDoacoes(Agora.AddTicks(-1)));
        Assert.Throws<CampanhaIndisponivelException>(() => campanha.GarantirQueAceitaDoacoes(Agora.AddDays(5)));
    }

    private static Campanha Criar(
        DateTimeOffset? inicio = null,
        DateTimeOffset? fim = null,
        decimal meta = 1000m,
        StatusCampanha status = StatusCampanha.Ativa) =>
        Campanha.Criar("Natal Solidário", "Cestas básicas.", inicio ?? Agora.AddDays(-1), fim ?? Agora.AddDays(30), meta, status, Agora);

    private static void Atualizar(Campanha campanha, DateTimeOffset dataFim, StatusCampanha status, DateTimeOffset agora) =>
        campanha.Atualizar(campanha.Titulo, campanha.Descricao, campanha.DataInicio, dataFim, campanha.MetaFinanceira, status, agora);
}
