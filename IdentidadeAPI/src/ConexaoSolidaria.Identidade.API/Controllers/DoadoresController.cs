using ConexaoSolidaria.Identidade.Application.DTOs;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConexaoSolidaria.Identidade.API.Controllers;

[ApiController]
[Route("api/doadores")]
public sealed class DoadoresController(IDoadorService doadorService) : ControllerBase
{
    /// <summary>Cadastra um doador. O perfil é sempre Doador, qualquer que seja o corpo enviado.</summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType<DoadorResponseDto>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<DoadorResponseDto>> Cadastrar(DoadorNovoDto dto, CancellationToken cancellationToken)
    {
        var doador = await doadorService.CadastrarAsync(dto, cancellationToken);
        return Created("/api/doadores/me", doador);
    }

    /// <summary>Devolve os dados do doador autenticado, com o CPF mascarado.</summary>
    [HttpGet("me")]
    [Authorize(Roles = nameof(PerfilUsuario.Doador))]
    [ResponseCache(NoStore = true)]
    [ProducesResponseType<DoadorResponseDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<DoadorResponseDto>> BuscarMeusDados(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var id))
            return Unauthorized();

        var doador = await doadorService.BuscarPorIdAsync(id, cancellationToken);
        return doador is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, detail: "Doador não encontrado.")
            : doador;
    }
}
