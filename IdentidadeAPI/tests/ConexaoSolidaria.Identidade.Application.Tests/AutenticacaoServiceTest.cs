using ConexaoSolidaria.Identidade.Application.DTOs;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Application.Services;
using ConexaoSolidaria.Identidade.Domain.Entities;
using ConexaoSolidaria.Identidade.Domain.Enums;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace ConexaoSolidaria.Identidade.Application.Tests;

[TestFixture]
public class AutenticacaoServiceTest
{
    private static readonly DateTimeOffset Agora = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private IUsuarioRepository _repositorio = null!;
    private IHashSenha _hashSenha = null!;
    private IGeradorToken _geradorToken = null!;
    private AutenticacaoService _service = null!;
    private Usuario _gestor = null!;

    [SetUp]
    public void Preparar()
    {
        _repositorio = Substitute.For<IUsuarioRepository>();
        _hashSenha = Substitute.For<IHashSenha>();
        _hashSenha.Gerar("Senha@123").Returns("hash-gerado");
        _geradorToken = Substitute.For<IGeradorToken>();
        _service = new AutenticacaoService(
            _repositorio, _hashSenha, _geradorToken, NullLogger<AutenticacaoService>.Instance);

        _gestor = Usuario.CriarGestor("Gestora", "gestora@example.com", "Senha@123", _hashSenha, Agora);
        _repositorio.BuscarPorEmailAsync("gestora@example.com", Arg.Any<CancellationToken>()).Returns(_gestor);
    }

    [Test]
    public async Task Autenticar_CredenciaisValidas_DevolveToken()
    {
        _hashSenha.Verificar("Senha@123", "hash-gerado").Returns(true);
        _geradorToken.Gerar(_gestor).Returns(("token", Agora.AddHours(2)));

        var resposta = await _service.AutenticarAsync(
            new LoginDto { Email = " Gestora@Example.com", Senha = "Senha@123" }, CancellationToken.None);

        Assert.That(resposta, Is.EqualTo(
            new TokenResponseDto("token", "Gestora", PerfilUsuario.GestorONG, Agora.AddHours(2))));
    }

    [Test]
    public async Task Autenticar_SenhaErrada_DevolveNulo()
    {
        var resposta = await _service.AutenticarAsync(
            new LoginDto { Email = "gestora@example.com", Senha = "Errada@123" }, CancellationToken.None);

        Assert.That(resposta, Is.Null);
        _geradorToken.DidNotReceiveWithAnyArgs().Gerar(default!);
    }

    [Test]
    public async Task Autenticar_EmailInexistente_AindaExecutaAVerificacaoDeSenha()
    {
        var resposta = await _service.AutenticarAsync(
            new LoginDto { Email = "ninguem@example.com", Senha = "Senha@123" }, CancellationToken.None);

        Assert.That(resposta, Is.Null);
        _hashSenha.Received(1).Verificar("Senha@123", null);
    }
}
