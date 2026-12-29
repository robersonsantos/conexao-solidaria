using ConexaoSolidaria.Campanhas.API.Extensions;
using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConexaoSolidaria.Campanhas.API.Controllers;

[ApiController]
[Route("api/campanhas")]
[Authorize(Roles = Perfis.GestorOng)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public sealed class CampanhasController(ICampanhaService campanhaService) : ControllerBase
{
    /// <summary>Lista todas as campanhas, em qualquer status.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CampanhaDto>>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken) =>
        Ok(await campanhaService.ListarAsync(cancellationToken));

    /// <summary>Detalha uma campanha.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<CampanhaDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken) =>
        Ok(await campanhaService.ObterPorIdAsync(id, cancellationToken));

    /// <summary>Cria uma campanha.</summary>
    [HttpPost]
    [ProducesResponseType<CampanhaDto>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Criar([FromBody] CampanhaEntradaDto dto, CancellationToken cancellationToken)
    {
        var campanha = await campanhaService.CriarAsync(dto, cancellationToken);
        return Created($"/api/campanhas/{campanha.Id}", campanha);
    }

    /// <summary>Edita uma campanha. O valor arrecadado não pode ser alterado por aqui.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<CampanhaDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] CampanhaEntradaDto dto, CancellationToken cancellationToken) =>
        Ok(await campanhaService.AtualizarAsync(id, dto, cancellationToken));
}
