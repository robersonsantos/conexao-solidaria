using ConexaoSolidaria.Identidade.Application.DTOs;
using ConexaoSolidaria.Identidade.Application.Exceptions;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Entities;
using ConexaoSolidaria.Identidade.Domain.Enums;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Validacoes;
using Microsoft.Extensions.Logging;

namespace ConexaoSolidaria.Identidade.Application.Services;

public sealed class DoadorService(
    IUsuarioRepository usuarioRepository,
    IHashSenha hashSenha,
    TimeProvider timeProvider,
    ILogger<DoadorService> logger) : IDoadorService
{
    public async Task<DoadorResponseDto> CadastrarAsync(DoadorNovoDto dto, CancellationToken cancellationToken)
    {
        // Consulta antes de criar para não gastar um hash BCrypt com e-mail repetido.
        // Cadastros simultâneos ainda são barrados pelo índice único, no repositório.
        if (await usuarioRepository.EmailExisteAsync(Email.NormalizarEValidar(dto.Email), cancellationToken))
            throw new EmailJaCadastradoException();

        var doador = Usuario.CriarDoador(
            dto.NomeCompleto, dto.Email, dto.Cpf, dto.Senha, hashSenha, timeProvider.GetUtcNow());

        await usuarioRepository.AdicionarAsync(doador, cancellationToken);
        logger.LogInformation("Doador {UsuarioId} cadastrado.", doador.Id);

        return MapearParaDto(doador);
    }

    public async Task<DoadorResponseDto?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var usuario = await usuarioRepository.BuscarPorIdAsync(id, cancellationToken);
        return usuario is { Perfil: PerfilUsuario.Doador } ? MapearParaDto(usuario) : null;
    }

    private static DoadorResponseDto MapearParaDto(Usuario doador) =>
        new(doador.Id, doador.NomeCompleto, doador.Email, Cpf.Mascarar(doador.Cpf!), doador.DataCadastro);
}
