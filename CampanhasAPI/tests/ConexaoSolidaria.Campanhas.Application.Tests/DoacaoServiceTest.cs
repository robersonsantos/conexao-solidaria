using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Exceptions;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Campanhas.Application.Services;
using ConexaoSolidaria.Campanhas.Domain.Entities;
using ConexaoSolidaria.Campanhas.Domain.Enums;
using ConexaoSolidaria.Campanhas.Domain.Exceptions;
using ConexaoSolidaria.Contratos.Eventos;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NUnit.Framework;

namespace ConexaoSolidaria.Campanhas.Application.Tests;

[TestFixture]
public class DoacaoServiceTest
{
    private static readonly DateTimeOffset Agora = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    private ICampanhaRepository _repository = null!;
    private IDoacaoPublisher _publisher = null!;
    private FakeTimeProvider _relogio = null!;
    private DoacaoService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<ICampanhaRepository>();
        _publisher = Substitute.For<IDoacaoPublisher>();
        _relogio = new FakeTimeProvider(Agora);
        _service = new DoacaoService(_repository, _publisher, _relogio, NullLogger<DoacaoService>.Instance);
    }

    [Test]
    public async Task Doar_EmCampanhaAtiva_DevePublicarOEventoSemGravarNoBanco()
    {
        var campanha = CampanhaCadastrada();
        var doadorId = Guid.NewGuid();
        DoacaoRecebidaEvent? evento = null;
        await _publisher.PublicarAsync(Arg.Do<DoacaoRecebidaEvent>(e => evento = e), Arg.Any<CancellationToken>());

        var resposta = await _service.DoarAsync(new DoacaoEntradaDto(campanha.Id, 50.25m), doadorId, CancellationToken.None);

        Assert.That(evento, Is.EqualTo(new DoacaoRecebidaEvent(resposta.IdDoacao, campanha.Id, doadorId, 50.25m, Agora)));
        Assert.That(resposta.IdDoacao, Is.Not.EqualTo(Guid.Empty));
        Assert.That(campanha.ValorTotalArrecadado, Is.Zero);
        await _repository.DidNotReceive().SalvarAlteracoesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Doar_EmCampanhaVencida_NaoDevePublicar()
    {
        var campanha = CampanhaCadastrada();
        _relogio.Advance(TimeSpan.FromDays(31));

        await Assert.ThrowsAsync<CampanhaIndisponivelException>(() =>
            _service.DoarAsync(new DoacaoEntradaDto(campanha.Id, 10m), Guid.NewGuid(), CancellationToken.None));

        await NadaPublicado();
    }

    [Test]
    public async Task Doar_EmCampanhaInexistente_NaoDevePublicar()
    {
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(() =>
            _service.DoarAsync(new DoacaoEntradaDto(Guid.NewGuid(), 10m), Guid.NewGuid(), CancellationToken.None));

        await NadaPublicado();
    }

    [Test]
    public async Task Doar_ComValorInvalido_NaoDevePublicar([Values("0", "-5", "10.999")] string valor)
    {
        var campanha = CampanhaCadastrada();
        var valorDoacao = decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture);

        await Assert.ThrowsAsync<RegraDeNegocioException>(() =>
            _service.DoarAsync(new DoacaoEntradaDto(campanha.Id, valorDoacao), Guid.NewGuid(), CancellationToken.None));

        await NadaPublicado();
    }

    private Campanha CampanhaCadastrada()
    {
        var campanha = Campanha.Criar(
            "Natal Solidário", "Cestas básicas.", Agora.AddDays(-1), Agora.AddDays(30), 1000m, StatusCampanha.Ativa, Agora);
        _repository.ObterPorIdAsync(campanha.Id, Arg.Any<CancellationToken>()).Returns(campanha);
        return campanha;
    }

    private Task NadaPublicado() =>
        _publisher.DidNotReceive().PublicarAsync(Arg.Any<DoacaoRecebidaEvent>(), Arg.Any<CancellationToken>());
}
