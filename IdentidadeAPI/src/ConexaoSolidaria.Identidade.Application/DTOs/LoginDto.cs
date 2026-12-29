using System.ComponentModel.DataAnnotations;

namespace ConexaoSolidaria.Identidade.Application.DTOs;

/// <summary>Credenciais de acesso.</summary>
public sealed record LoginDto
{
    /// <summary>E-mail cadastrado.</summary>
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    public string Email { get; init; } = string.Empty;

    /// <summary>Senha do usuário.</summary>
    [Required(ErrorMessage = "A senha é obrigatória.")]
    public string Senha { get; init; } = string.Empty;

    // O ToString gerado pelo record exporia a senha caso o objeto fosse registrado em log.
    public override string ToString() => nameof(LoginDto);
}
