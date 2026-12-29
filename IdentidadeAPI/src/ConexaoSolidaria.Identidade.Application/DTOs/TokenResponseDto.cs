using ConexaoSolidaria.Identidade.Domain.Enums;

namespace ConexaoSolidaria.Identidade.Application.DTOs;

/// <summary>Resultado da autenticação.</summary>
/// <param name="Token">JWT a ser enviado no cabeçalho Authorization: Bearer.</param>
/// <param name="Nome">Nome do usuário.</param>
/// <param name="Perfil">Perfil de acesso.</param>
/// <param name="ExpiraEm">Data e hora de expiração do token.</param>
public sealed record TokenResponseDto(
    string Token,
    string Nome,
    PerfilUsuario Perfil,
    DateTimeOffset ExpiraEm)
{
    public override string ToString() => nameof(TokenResponseDto);
}
