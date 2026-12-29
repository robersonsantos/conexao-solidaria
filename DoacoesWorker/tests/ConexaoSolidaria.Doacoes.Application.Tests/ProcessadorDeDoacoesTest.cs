using ConexaoSolidaria.Contratos.Eventos;
using ConexaoSolidaria.Doacoes.Application.Exceptions;
using ConexaoSolidaria.Doacoes.Application.Interfaces;
using ConexaoSolidaria.Doacoes.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace ConexaoSolidaria.Doacoes.Application.Tests;

[TestFixture]
public class ProcessadorDeDoacoesTest
{
    private static readonly DateTimeOffset Agora = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DoacaoRecebidaEvent Evento =
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 150.50m, Agora.AddSeconds(-2));

    private IDoacaoRepository _doacoes = null!;
    private IAuditoriaRepository _auditoria = null!;
    private IDoacaoMetricas _metricas = null!;
    private ProcessadorDeDoacoes _processador = null!;

    [SetUp]
    public void SetUp()
    {
        _doacoes = Substitute.For<IDoacaoRepository>();
        _auditoria = Substitute.For<IAuditoriaRepository>();
        _metricas = Substitute.For<IDoacaoMetricas>();
        _processador = new ProcessadorDeDoacoes(
            _doacoes, _auditoria, _metricas, new FakeTimeProvider(Agora), NullLogger<ProcessadorDeDoacoes>.Instance);
    }

    [Test]
    public async Task DoacaoNova_ContabilizaValorEAudita()
    {
        _doacoes.RegistrarAsync(Evento, Agora, Arg.Any<CancellationToken>()).Returns(new RegistroDoacao(true, Agora));

        Assert.That(await _processador.ProcessarAsync(Evento, CancellationToken.None), Is.True);

        _metricas.Received(1).RegistrarSucesso(150.50m);
        await _auditoria.Received(1).SalvarAsync(Evento, Agora, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DoacaoJaSomada_NaoContabilizaDeNovoERefazAuditoriaComDataOriginal()
    {
        var original = Agora.AddMinutes(-5);
        _doacoes.RegistrarAsync(Evento, Agora, Arg.Any<CancellationToken>()).Returns(new RegistroDoacao(false, original));

        Assert.That(await _processador.ProcessarAsync(Evento, CancellationToken.None), Is.False);

        _metricas.DidNotReceiveWithAnyArgs().RegistrarSucesso(default);
        await _auditoria.Received(1).SalvarAsync(Evento, original, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task FalhaNaAuditoria_PropagaParaGerarNovaTentativa()
    {
        _doacoes.RegistrarAsync(Evento, Agora, Arg.Any<CancellationToken>()).Returns(new RegistroDoacao(true, Agora));
        _auditoria.SalvarAsync(Evento, Agora, Arg.Any<CancellationToken>()).ThrowsAsync(new TimeoutException());

        await Assert.ThrowsAsync<TimeoutException>(() => _processador.ProcessarAsync(Evento, CancellationToken.None));
    }

    [Test]
    public async Task CampanhaInexistente_PropagaSemAuditarNemContabilizar()
    {
        _doacoes.RegistrarAsync(Evento, Agora, Arg.Any<CancellationToken>())
            .ThrowsAsync(new CampanhaNaoEncontradaException(Evento.CampanhaId));

        await Assert.ThrowsAsync<CampanhaNaoEncontradaException>(() => _processador.ProcessarAsync(Evento, CancellationToken.None));

        _metricas.DidNotReceiveWithAnyArgs().RegistrarSucesso(default);
        await _auditoria.DidNotReceiveWithAnyArgs().SalvarAsync(default!, default, default);
    }
}
