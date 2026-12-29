using System.Text.RegularExpressions;
using ConexaoSolidaria.Identidade.Domain.Exceptions;

namespace ConexaoSolidaria.Identidade.Domain.Validacoes;

public static partial class Cpf
{
    /// <summary>Valida o CPF (com ou sem pontuação) e devolve somente os 11 dígitos.</summary>
    public static string Normalizar(string cpf)
    {
        var informado = cpf.Trim();
        if (!Formato().IsMatch(informado))
            throw new RegraDeNegocioException("CPF inválido.");

        var digitos = informado.Replace(".", "").Replace("-", "");
        if (digitos.Distinct().Count() == 1
            || digitos[9] != CalcularDigito(digitos.AsSpan(0, 9))
            || digitos[10] != CalcularDigito(digitos.AsSpan(0, 10)))
            throw new RegraDeNegocioException("CPF inválido.");

        return digitos;
    }

    /// <summary>Exibe apenas os seis dígitos centrais: <c>***.456.789-**</c>.</summary>
    public static string Mascarar(string digitos) => $"***.{digitos[3..6]}.{digitos[6..9]}-**";

    private static char CalcularDigito(ReadOnlySpan<char> digitos)
    {
        var soma = 0;
        for (var i = 0; i < digitos.Length; i++)
            soma += (digitos[i] - '0') * (digitos.Length + 1 - i);

        var resto = soma % 11;
        return (char)('0' + (resto < 2 ? 0 : 11 - resto));
    }

    [GeneratedRegex(@"^(?:[0-9]{11}|[0-9]{3}\.[0-9]{3}\.[0-9]{3}-[0-9]{2})\z")]
    private static partial Regex Formato();
}
