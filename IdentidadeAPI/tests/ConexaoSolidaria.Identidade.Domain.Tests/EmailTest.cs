using ConexaoSolidaria.Identidade.Domain.Exceptions;
using ConexaoSolidaria.Identidade.Domain.Validacoes;
using NUnit.Framework;

namespace ConexaoSolidaria.Identidade.Domain.Tests;

[TestFixture]
public class EmailTest
{
    [Test]
    public void NormalizarEValidar_RemoveEspacosEUsaMinusculas() =>
        Assert.That(Email.NormalizarEValidar("  Maria.Silva@Example.COM "), Is.EqualTo("maria.silva@example.com"));

    [TestCase("maria")]
    [TestCase("maria@example")]
    [TestCase("maria@@example.com")]
    [TestCase("maria silva@example.com")]
    [TestCase("maria@example..com")]
    public void NormalizarEValidar_FormatoInvalido_LancaRegraDeNegocio(string email) =>
        Assert.Throws<RegraDeNegocioException>(() => Email.NormalizarEValidar(email));

    [Test]
    public void NormalizarEValidar_AcimaDoTamanhoDaColuna_LancaRegraDeNegocio() =>
        Assert.Throws<RegraDeNegocioException>(() => Email.NormalizarEValidar(new string('a', 243) + "@example.com"));
}
