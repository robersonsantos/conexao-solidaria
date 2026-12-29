namespace ConexaoSolidaria.Identidade.Application.DTOs;

/// <summary>Dados do doador autenticado.</summary>
/// <param name="Id">Identificador do usuário.</param>
/// <param name="NomeCompleto">Nome completo.</param>
/// <param name="Email">E-mail normalizado.</param>
/// <param name="Cpf">CPF mascarado, no formato ***.456.789-**.</param>
/// <param name="DataCadastro">Data e hora do cadastro.</param>
public sealed record DoadorResponseDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string Cpf,
    DateTimeOffset DataCadastro)
{
    public override string ToString() => $"{nameof(DoadorResponseDto)} {Id}";
}
