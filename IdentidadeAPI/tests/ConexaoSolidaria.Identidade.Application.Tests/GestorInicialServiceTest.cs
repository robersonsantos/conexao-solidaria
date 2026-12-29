using ConexaoSolidaria.Identidade.Application.Exceptions;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Application.Services;
using ConexaoSolidaria.Identidade.Domain.Entities;
using ConexaoSolidaria.Identidade.Domain.Enums;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace ConexaoSolidaria.Identidade.Application.Tests;

[TestFixture]
public class GestorInicialServiceTest
{
    private const string EmailGestor = "gestora@example.com";

    private IUsuarioRepository _repositorio = null!;
    private IHashSenha _hashSenha = null!;
    private GestorInicialService _service = null!;

    [SetUp]
    public void Preparar()
    {
        _repositorio = Substitute.For<IUsuarioRepository>();
        _hashSenha = Substitute.For<IHashSenha>();
        _hashSenha.Gerar(Arg.Any<string>()).Returns("hash-gerado");
        _service = new GestorInicialService(
            _repositorio, _hashSenha, TimeProvider.System, NullLogger<GestorInicialService>.Instance);
    }

    [Test]
    public async Task Garantir_SemGestor_CriaComPerfilGestorESemCpf()
    {
        await Garantir();

        await _repositorio.Received(1).AdicionarAsync(
            Arg.Is<Usuario>(u => u.Perfil == PerfilUsuario.GestorONG && u.Cpf == null && u.Email == EmailGestor),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Garantir_GestorJaExiste_NaoGravaDeNovo()
    {
        var gestor = NovoGestor();
        _repositorio.BuscarPorEmailAsync(EmailGestor, Arg.Any<CancellationToken>()).Returns(gestor);

        await Garantir();

        await _repositorio.DidNotReceiveWithAnyArgs().AdicionarAsync(default!, default);
    }

    [Test]
    public async Task Garantir_OutraReplicaCriouAntes_NaoFalha()
    {
        var gestor = NovoGestor();
        _repositorio.BuscarPorEmailAsync(EmailGestor, Arg.Any<CancellationToken>()).Returns(null, gestor);
        _repositorio.AdicionarAsync(Arg.Any<Usuario>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailJaCadastradoException());

        await Assert.DoesNotThrowAsync(Garantir);
    }

    [Test]
    public async Task Garantir_EmailPertenceADoador_FalhaSemPromover()
    {
        var doador = Usuario.CriarDoador(
            "Maria da Silva", EmailGestor, "52998224725", "Senha@123", _hashSenha, DateTimeOffset.UnixEpoch);
        _repositorio.BuscarPorEmailAsync(EmailGestor, Arg.Any<CancellationToken>()).Returns(doador);

        await Assert.ThrowsAsync<InvalidOperationException>(Garantir);
        Assert.That(doador.Perfil, Is.EqualTo(PerfilUsuario.Doador));
    }

    private Task Garantir() =>
        _service.GarantirAsync("Gestora", "Gestora@Example.com", "Senha@123", CancellationToken.None);

    private Usuario NovoGestor() =>
        Usuario.CriarGestor("Gestora", EmailGestor, "Senha@123", _hashSenha, DateTimeOffset.UnixEpoch);
}
