using System.Text;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Validacoes;

namespace ConexaoSolidaria.Identidade.Infrastructure.Seguranca;

public sealed class HashSenhaBcrypt : IHashSenha
{
    private const int FatorDeTrabalho = 12;

    private readonly string _hashFicticio = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString(), FatorDeTrabalho);

    public string Gerar(string senha) => BCrypt.Net.BCrypt.HashPassword(senha, FatorDeTrabalho);

    public bool Verificar(string senha, string? hash)
    {
        // Acima do limite o BCrypt compararia só o começo da senha.
        if (hash is null || Encoding.UTF8.GetByteCount(senha) > PoliticaDeSenha.MaximoBytes)
        {
            BCrypt.Net.BCrypt.Verify(string.Empty, _hashFicticio);
            return false;
        }

        return BCrypt.Net.BCrypt.Verify(senha, hash);
    }
}
