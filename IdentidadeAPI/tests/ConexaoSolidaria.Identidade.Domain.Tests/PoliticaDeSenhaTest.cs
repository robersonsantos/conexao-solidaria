using ConexaoSolidaria.Identidade.Domain.Exceptions;
using ConexaoSolidaria.Identidade.Domain.Validacoes;
using NUnit.Framework;

namespace ConexaoSolidaria.Identidade.Domain.Tests;

[TestFixture]
public class PoliticaDeSenhaTest
{
    [TestCase("Abcdef1!")]
    [TestCase("abcdefg_1", Description = "Sublinhado conta como caractere especial")]
    public void Validar_SenhaForte_NaoLanca(string senha) =>
        Assert.DoesNotThrow(() => PoliticaDeSenha.Validar(senha));

    [TestCase("Abcde1!", Description = "Sete caracteres")]
    [TestCase("12345678!", Description = "Sem letra")]
    [TestCase("Abcdefgh!", Description = "Sem número")]
    [TestCase("Abcdefg1", Description = "Sem caractere especial")]
    [TestCase("Abcdefg 1", Description = "Espaço não é caractere especial")]
    public void Validar_SenhaFraca_LancaRegraDeNegocio(string senha) =>
        Assert.Throws<RegraDeNegocioException>(() => PoliticaDeSenha.Validar(senha));

    [Test]
    public void Validar_LimiteEhMedidoEmBytes()
    {
        Assert.DoesNotThrow(() => PoliticaDeSenha.Validar("1!" + new string('a', 70)));
        Assert.Throws<RegraDeNegocioException>(() => PoliticaDeSenha.Validar("1!" + new string('a', 71)));
        Assert.Throws<RegraDeNegocioException>(() => PoliticaDeSenha.Validar("1!" + new string('ã', 36)));
    }
}
