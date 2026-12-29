using ConexaoSolidaria.Identidade.Application.Exceptions;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Entities;
using ConexaoSolidaria.Identidade.Domain.Enums;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Validacoes;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Identidade.Application.Services;

public sealed class GestorInicialService(
    IUsuarioRepository usuarioRepository,
    IHashSenha hashSenha,
    TimeProvider timeProvider,
    ILogger<GestorInicialService> logger) : IGestorInicialService
{
    public async Task GarantirAsync(string nome, string email, string senha, CancellationToken cancellationToken)
    {
        var emailNormalizado = Email.NormalizarEValidar(email);
        var existente = await usuarioRepository.BuscarPorEmailAsync(emailNormalizado, cancellationToken);

        if (existente is null)
        {
            var gestor = Usuario.CriarGestor(nome, emailNormalizado, senha, hashSenha, timeProvider.GetUtcNow());
            try
            {
                await usuarioRepository.AdicionarAsync(gestor, cancellationToken);
                logger.LogInformation("Gestor inicial {UsuarioId} criado.", gestor.Id);
                return;
            }
            catch (EmailJaCadastradoException)
            {
                // Outra réplica gravou primeiro.
                existente = await usuarioRepository.BuscarPorEmailAsync(emailNormalizado, cancellationToken);
            }
        }

        // Promover um doador existente daria acesso de gestor a quem se cadastrou antes com esse e-mail.
        if (existente?.Perfil != PerfilUsuario.GestorONG)
            throw new InvalidOperationException("O e-mail configurado em Gestor__Email pertence a um usuário que não é gestor.");
    }
}
