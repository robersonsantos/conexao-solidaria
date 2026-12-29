using System.ComponentModel.DataAnnotations;
using ConexaoSolidaria.Campanhas.Domain.Enums;

namespace ConexaoSolidaria.Campanhas.Application.DTOs;

/// <summary>Dados para criar ou editar uma campanha. Todos os campos são obrigatórios.</summary>
/// <param name="Titulo">Título, com até 150 caracteres.</param>
/// <param name="Descricao">Descrição, com até 2000 caracteres.</param>
/// <param name="DataInicio">Início do período de arrecadação.</param>
/// <param name="DataFim">Fim do período de arrecadação; deve ser futura e posterior ao início.</param>
/// <param name="MetaFinanceira">Meta em reais, maior que zero e com até 2 casas decimais.</param>
/// <param name="Status">Ativa, Concluida ou Cancelada.</param>
public sealed record CampanhaEntradaDto(
    [Required(ErrorMessage = "O título é obrigatório.")] string? Titulo,
    [Required(ErrorMessage = "A descrição é obrigatória.")] string? Descricao,
    [Required(ErrorMessage = "A data de início é obrigatória.")] DateTimeOffset? DataInicio,
    [Required(ErrorMessage = "A data de fim é obrigatória.")] DateTimeOffset? DataFim,
    [Required(ErrorMessage = "A meta financeira é obrigatória.")] decimal? MetaFinanceira,
    [Required(ErrorMessage = "O status é obrigatório.")] StatusCampanha? Status);

/// <summary>Campanha completa, para a gestão da ONG.</summary>
public sealed record CampanhaDto(
    Guid Id,
    string Titulo,
    string Descricao,
    DateTimeOffset DataInicio,
    DateTimeOffset DataFim,
    decimal MetaFinanceira,
    StatusCampanha Status,
    decimal ValorTotalArrecadado);

/// <summary>Campanha ativa exibida no painel público de transparência.</summary>
public sealed record CampanhaTransparenciaDto(
    Guid Id,
    string Titulo,
    decimal MetaFinanceira,
    decimal ValorTotalArrecadado);
