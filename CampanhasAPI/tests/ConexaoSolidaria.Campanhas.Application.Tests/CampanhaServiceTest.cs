using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Exceptions;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Campanhas.Application.Services;
using ConexaoSolidaria.Campanhas.Domain.Entities;
using ConexaoSolidaria.Campanhas.Domain.Enums;
using ConexaoSolidaria.Campanhas.Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NUnit.Framework;

namespace ConexaoSolidaria.Campanhas.Application.Tests;

[TestFixture]
public class CampanhaServiceTest
{
    private static readonly DateTimeOffset Agora = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    private ICampanhaRepository _repository = null!;
    private CampanhaService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<ICampanhaRepository>();
        _service = new CampanhaService(_repository, new FakeTimeProvider(Agora), NullLogger<CampanhaService>.Instance);
    }

    [Test]
    public async Task Criar_ComDataFimVencidaPeloRelogioInjetado_NaoDeveGravar()
    {
        await Assert.ThrowsAsync<RegraDeNegocioException>(() =>
            _service.CriarAsync(Entrada(dataFim: Agora.AddMinutes(-1)), CancellationToken.None));

        await _repository.DidNotReceive().AdicionarAsync(Arg.Any<Campanha>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Atualizar_CampanhaExistente_DeveSalvarOsNovosDados()
    {
        var campanha = Campanha.Criar(
            "Antigo", "Antiga", Agora.AddDays(-1), Agora.AddDays(30), 10m, StatusCampanha.Ativa, Agora);
        _repository.ObterPorIdAsync(campanha.Id, Arg.Any<CancellationToken>()).Returns(campanha);

        var resposta = await _service.AtualizarAsync(campanha.Id, Entrada(status: StatusCampanha.Cancelada), CancellationToken.None);

        Assert.That(resposta.Titulo, Is.EqualTo("Natal Solidário"));
        Assert.That(resposta.Status, Is.EqualTo(StatusCampanha.Cancelada));
        await _repository.Received(1).SalvarAlteracoesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Atualizar_CampanhaInexistente_DeveInformarQueNaoFoiEncontrada() =>
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(() =>
            _service.AtualizarAsync(Guid.NewGuid(), Entrada(), CancellationToken.None));

    private static CampanhaEntradaDto Entrada(DateTimeOffset? dataFim = null, StatusCampanha status = StatusCampanha.Ativa) =>
        new("Natal Solidário", "Cestas básicas.", Agora.AddDays(-2), dataFim ?? Agora.AddDays(30), 1000m, status);
}
