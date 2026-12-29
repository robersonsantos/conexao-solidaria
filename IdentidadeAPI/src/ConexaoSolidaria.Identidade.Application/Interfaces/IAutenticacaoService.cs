using ConexaoSolidaria.Identidade.Application.DTOs;

namespace ConexaoSolidaria.Identidade.Application.Interfaces;

public interface IAutenticacaoService
{
    /// <summary>Devolve o token ou <c>null</c> quando as credenciais são inválidas.</summary>
    Task<TokenResponseDto?> AutenticarAsync(LoginDto dto, CancellationToken cancellationToken);
}
