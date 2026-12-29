using System.ComponentModel.DataAnnotations;

namespace ConexaoSolidaria.Identidade.Application.DTOs;

/// <summary>Dados para o cadastro público de um doador.</summary>
public sealed record DoadorNovoDto
{
    /// <summary>Nome completo, de 3 a 150 caracteres.</summary>
    [Required(ErrorMessage = "O nome completo é obrigatório.")]
    public string NomeCompleto { get; init; } = string.Empty;

    /// <summary>E-mail, único no sistema.</summary>
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    public string Email { get; init; } = string.Empty;

    /// <summary>CPF no formato 000.000.000-00 ou somente os 11 dígitos.</summary>
    [Required(ErrorMessage = "O CPF é obrigatório.")]
    public string Cpf { get; init; } = string.Empty;

    /// <summary>Senha de 8 a 72 caracteres, com letra, número e caractere especial.</summary>
    [Required(ErrorMessage = "A senha é obrigatória.")]
    public string Senha { get; init; } = string.Empty;

    // O ToString gerado pelo record exporia senha, CPF e e-mail caso o objeto fosse registrado em log.
    public override string ToString() => nameof(DoadorNovoDto);
}
