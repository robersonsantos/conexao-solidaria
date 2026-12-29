using ConexaoSolidaria.Identidade.Domain.Enums;
using ConexaoSolidaria.Identidade.Domain.Exceptions;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Validacoes;

namespace ConexaoSolidaria.Identidade.Domain.Entities;

public sealed class Usuario
{
    public const int NomeMinimo = 3;
    public const int NomeMaximo = 150;

    public Guid Id { get; private set; }
    public string NomeCompleto { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Cpf { get; private set; }
    public string SenhaHash { get; private set; } = string.Empty;
    public PerfilUsuario Perfil { get; private set; }
    public DateTimeOffset DataCadastro { get; private set; }

    private Usuario() { }

    public static Usuario CriarDoador(
        string nomeCompleto, string email, string cpf, string senha, IHashSenha hashSenha, DateTimeOffset agora) =>
        Criar(nomeCompleto, email, Validacoes.Cpf.Normalizar(cpf), senha, PerfilUsuario.Doador, hashSenha, agora);

    public static Usuario CriarGestor(
        string nomeCompleto, string email, string senha, IHashSenha hashSenha, DateTimeOffset agora) =>
        Criar(nomeCompleto, email, null, senha, PerfilUsuario.GestorONG, hashSenha, agora);

    private static Usuario Criar(
        string nomeCompleto, string email, string? cpf, string senha,
        PerfilUsuario perfil, IHashSenha hashSenha, DateTimeOffset agora)
    {
        var nome = nomeCompleto.Trim();
        if (nome.Length is < NomeMinimo or > NomeMaximo)
            throw new RegraDeNegocioException($"O nome completo deve ter entre {NomeMinimo} e {NomeMaximo} caracteres.");

        var emailNormalizado = Validacoes.Email.NormalizarEValidar(email);
        PoliticaDeSenha.Validar(senha);

        return new Usuario
        {
            Id = Guid.NewGuid(),
            NomeCompleto = nome,
            Email = emailNormalizado,
            Cpf = cpf,
            SenhaHash = hashSenha.Gerar(senha),
            Perfil = perfil,
            DataCadastro = agora
        };
    }
}
