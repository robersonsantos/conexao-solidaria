using ConexaoSolidaria.Identidade.Domain.Exceptions;
using ConexaoSolidaria.Identidade.Domain.Validacoes;
using NUnit.Framework;

namespace ConexaoSolidaria.Identidade.Domain.Tests;

[TestFixture]
public class CpfTest
{
    [TestCase("529.982.247-25")]
    [TestCase("52998224725")]
    [TestCase(" 52998224725 ")]
    public void Normalizar_CpfValido_DevolveSomenteDigitos(string cpf) =>
        Assert.That(Cpf.Normalizar(cpf), Is.EqualTo("52998224725"));

    [TestCase("529.982.247-24", Description = "Segundo dígito verificador errado")]
    [TestCase("529.982.247-15", Description = "Primeiro dígito verificador errado")]
    [TestCase("111.111.111-11", Description = "Sequência repetida")]
    [TestCase("529982247-25", Description = "Pontuação parcial")]
    [TestCase("5299822472", Description = "Dez dígitos")]
    [TestCase("٥٢٩٩٨٢٢٤٧٢٥", Description = "Dígitos não ASCII")]
    [TestCase("")]
    public void Normalizar_CpfInvalido_LancaRegraDeNegocio(string cpf) =>
        Assert.Throws<RegraDeNegocioException>(() => Cpf.Normalizar(cpf));

    [Test]
    public void Normalizar_DigitoVerificadorZero_EhAceito() =>
        Assert.That(Cpf.Normalizar("123.456.789-09"), Is.EqualTo("12345678909"));

    [Test]
    public void Mascarar_ExibeApenasOsDigitosCentrais() =>
        Assert.That(Cpf.Mascarar("52998224725"), Is.EqualTo("***.982.247-**"));
}
