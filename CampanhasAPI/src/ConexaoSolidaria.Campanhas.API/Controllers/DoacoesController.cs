using ConexaoSolidaria.Campanhas.API.Extensions;
using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConexaoSolidaria.Campanhas.API.Controllers;

[ApiController]
[Route("api/doacoes")]
[Authorize(Roles = Perfis.Doador)]
public sealed class DoacoesController(IDoacaoService doacaoService) : ControllerBase
{
    /// <summary>Recebe uma doação. O processamento é assíncrono: o total da campanha muda depois da resposta.</summary>
    [HttpPost]
    [ProducesResponseType<DoacaoAceitaDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<IActionResult> Doar([FromBody] DoacaoEntradaDto dto, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var doadorId))
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "O token não identifica o doador.");

        return Accepted(await doacaoService.DoarAsync(dto, doadorId, cancellationToken));
    }
}
