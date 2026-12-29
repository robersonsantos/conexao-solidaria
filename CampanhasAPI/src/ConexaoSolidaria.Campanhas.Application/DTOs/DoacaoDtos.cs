using System.ComponentModel.DataAnnotations;

namespace ConexaoSolidaria.Campanhas.Application.DTOs;

/// <summary>Intenção de doação do doador autenticado.</summary>
/// <param name="IdCampanha">Campanha que receberá a doação.</param>
/// <param name="ValorDoacao">Valor em reais, maior que zero e com até 2 casas decimais.</param>
public sealed record DoacaoEntradaDto(
    [Required(ErrorMessage = "A campanha é obrigatória.")] Guid? IdCampanha,
    [Required(ErrorMessage = "O valor da doação é obrigatório.")] decimal? ValorDoacao);

/// <summary>Doação aceita para processamento. O total da campanha é atualizado depois, de forma assíncrona.</summary>
public sealed record DoacaoAceitaDto(
    Guid IdDoacao,
    Guid IdCampanha,
    decimal ValorDoacao,
    DateTimeOffset RecebidaEm);
