using ConexaoSolidaria.Identidade.Application.DTOs;
using ConexaoSolidaria.Identidade.Application.Exceptions;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Application.Services;
using ConexaoSolidaria.Identidade.Domain.Entities;
using ConexaoSolidaria.Identidade.Domain.Enums;
using ConexaoSolidaria.Identidade.Domain.Exceptions;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NUnit.Framework;

namespace ConexaoSolidaria.Identidade.Application.Tests;

[TestFixture]
public class DoadorServiceTest
{
    private static readonly DateTimeOffset Agora = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private IUsuarioRepository _repositorio = null!;
    private IHashSenha _hashSenha = null!;
    private DoadorService _service = null!;

    [SetUp]
    public void Preparar()
    {
        _repositorio = Substitute.For<IUsuarioRepository>();
        _hashSenha = Substitute.For<IHashSenha>();
        _hashSenha.Gerar("Senha@123").Returns("hash-gerado");
        _service = new DoadorService(
            _repositorio, _hashSenha, new FakeTimeProvider(Agora), NullLogger<DoadorService>.Instance);
    }

    [Test]
    public async Task Cadastrar_DadosValidos_GravaDoadorNormalizadoComHashEDevolveCpfMascarado()
    {
        Usuario? gravado = null;
        await _repositorio.AdicionarAsync(Arg.Do<Usuario>(u => gravado = u), Arg.Any<CancellationToken>());

        var resposta = await _service.CadastrarAsync(NovoDoador(), CancellationToken.None);

        Assert.That(gravado, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(gravado!.Perfil, Is.EqualTo(PerfilUsuario.Doador));
            Assert.That(gravado.Email, Is.EqualTo("maria@example.com"));
            Assert.That(gravado.Cpf, Is.EqualTo("52998224725"));
            Assert.That(gravado.SenhaHash, Is.EqualTo("hash-gerado"));
            Assert.That(gravado.DataCadastro, Is.EqualTo(Agora));
            Assert.That(resposta.Id, Is.EqualTo(gravado.Id));
            Assert.That(resposta.Cpf, Is.EqualTo("***.982.247-**"));
        }
    }

    [Test]
    public async Task Cadastrar_EmailJaExistente_RecusaSemGerarHash()
    {
        _repositorio.EmailExisteAsync("maria@example.com", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<EmailJaCadastradoException>(
            () => _service.CadastrarAsync(NovoDoador(), CancellationToken.None));

        _hashSenha.DidNotReceiveWithAnyArgs().Gerar(default!);
        await _repositorio.DidNotReceiveWithAnyArgs().AdicionarAsync(default!, default);
    }

    [TestCase("529.982.247-24", "Senha@123")]
    [TestCase("529.982.247-25", "senhafraca")]
    public async Task Cadastrar_CpfOuSenhaInvalidos_NaoGrava(string cpf, string senha)
    {
        await Assert.ThrowsAsync<RegraDeNegocioException>(
            () => _service.CadastrarAsync(NovoDoador() with { Cpf = cpf, Senha = senha }, CancellationToken.None));

        _hashSenha.DidNotReceiveWithAnyArgs().Gerar(default!);
        await _repositorio.DidNotReceiveWithAnyArgs().AdicionarAsync(default!, default);
    }

    private static DoadorNovoDto NovoDoador() => new()
    {
        NomeCompleto = "Maria da Silva",
        Email = " Maria@Example.com ",
        Cpf = "529.982.247-25",
        Senha = "Senha@123"
    };
}
