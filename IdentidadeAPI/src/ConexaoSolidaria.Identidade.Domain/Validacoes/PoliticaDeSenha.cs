using System.Text;
using ConexaoSolidaria.Identidade.Domain.Exceptions;

namespace ConexaoSolidaria.Identidade.Domain.Validacoes;

public static class PoliticaDeSenha
{
    public const int MinimoCaracteres = 8;

    /// <summary>O BCrypt ignora tudo o que passa de 72 bytes; acima disso a senha é recusada em vez de truncada.</summary>
    public const int MaximoBytes = 72;

    public static void Validar(string senha)
    {
        var valida = senha.Length >= MinimoCaracteres
            && Encoding.UTF8.GetByteCount(senha) <= MaximoBytes
            && senha.Any(char.IsLetter)
            && senha.Any(char.IsAsciiDigit)
            && senha.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));

        if (!valida)
            throw new RegraDeNegocioException(
                "A senha deve ter no mínimo 8 caracteres e no máximo 72 bytes, " +
                "com ao menos uma letra, um número e um caractere especial.");
    }
}
