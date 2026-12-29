using System.Text.RegularExpressions;
using ConexaoSolidaria.Identidade.Domain.Exceptions;

namespace ConexaoSolidaria.Identidade.Domain.Validacoes;

public static partial class Email
{
    public const int TamanhoMaximo = 254;

    public static string Normalizar(string email) => email.Trim().ToLowerInvariant();

    /// <summary>Normaliza e valida o formato do e-mail.</summary>
    public static string NormalizarEValidar(string email)
    {
        var normalizado = Normalizar(email);
        if (normalizado.Length > TamanhoMaximo || !Formato().IsMatch(normalizado))
            throw new RegraDeNegocioException("E-mail inválido.");

        return normalizado;
    }

    [GeneratedRegex(@"^[a-z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-z0-9-]+(?:\.[a-z0-9-]+)+\z")]
    private static partial Regex Formato();
}
