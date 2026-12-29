using ConexaoSolidaria.Campanhas.Application.DTOs;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConexaoSolidaria.Campanhas.API.Controllers;

[ApiController]
[Route("api/transparencia")]
[AllowAnonymous]
public sealed class TransparenciaController(ICampanhaService campanhaService) : ControllerBase
{
    /// <summary>Painel público: campanhas ativas, com a meta e o total arrecadado.</summary>
    [HttpGet("campanhas")]
    [ProducesResponseType<IReadOnlyList<CampanhaTransparenciaDto>>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> ListarAtivas(CancellationToken cancellationToken) =>
        Ok(await campanhaService.ListarAtivasAsync(cancellationToken));
}
