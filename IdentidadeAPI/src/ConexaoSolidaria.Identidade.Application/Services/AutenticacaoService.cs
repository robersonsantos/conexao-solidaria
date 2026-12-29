using ConexaoSolidaria.Identidade.Application.DTOs;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Validacoes;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Identidade.Application.Services;

public sealed class AutenticacaoService(
    IUsuarioRepository usuarioRepository,
    IHashSenha hashSenha,
    IGeradorToken geradorToken,
    ILogger<AutenticacaoService> logger) : IAutenticacaoService
{
    public async Task<TokenResponseDto?> AutenticarAsync(LoginDto dto, CancellationToken cancellationToken)
    {
        var usuario = await usuarioRepository.BuscarPorEmailAsync(Email.Normalizar(dto.Email), cancellationToken);

        // A verificação roda mesmo sem usuário, para o tempo de resposta não denunciar e-mails cadastrados.
        var senhaConfere = hashSenha.Verificar(dto.Senha, usuario?.SenhaHash);
        if (usuario is null || !senhaConfere)
        {
            logger.LogWarning("Tentativa de autenticação recusada.");
            return null;
        }

        var (token, expiraEm) = geradorToken.Gerar(usuario);
        logger.LogInformation("Usuário {UsuarioId} autenticado.", usuario.Id);

        return new TokenResponseDto(token, usuario.NomeCompleto, usuario.Perfil, expiraEm);
    }
}
