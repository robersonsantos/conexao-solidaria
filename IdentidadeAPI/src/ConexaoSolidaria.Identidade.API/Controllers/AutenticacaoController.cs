using ConexaoSolidaria.Identidade.Application.DTOs;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConexaoSolidaria.Identidade.API.Controllers;

[ApiController]
[Route("api/autenticacao")]
public sealed class AutenticacaoController(IAutenticacaoService autenticacaoService) : ControllerBase
{
    /// <summary>Autentica um gestor ou doador e devolve um token JWT.</summary>
    [HttpPost]
    [AllowAnonymous]
    [ResponseCache(NoStore = true)]
    [ProducesResponseType<TokenResponseDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<TokenResponseDto>> Autenticar(LoginDto dto, CancellationToken cancellationToken)
    {
        var resultado = await autenticacaoService.AutenticarAsync(dto, cancellationToken);
        return resultado is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "E-mail ou senha inválidos.")
            : resultado;
    }
}
