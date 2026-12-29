using ConexaoSolidaria.Campanhas.Application.Exceptions;
using ConexaoSolidaria.Campanhas.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConexaoSolidaria.Campanhas.API.Middlewares;

public sealed class TratadorDeExcecoes(
    IProblemDetailsService problemDetailsService,
    ILogger<TratadorDeExcecoes> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var (status, detalhe) = exception switch
        {
            RegraDeNegocioException => (StatusCodes.Status400BadRequest, exception.Message),
            RecursoNaoEncontradoException => (StatusCodes.Status404NotFound, exception.Message),
            CampanhaIndisponivelException => (StatusCodes.Status409Conflict, exception.Message),
            MensageriaIndisponivelException => (StatusCodes.Status503ServiceUnavailable, exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "Ocorreu um erro interno. Tente novamente mais tarde.")
        };

        if (status == StatusCodes.Status503ServiceUnavailable)
            logger.LogWarning(exception.InnerException, "Falha ao publicar a doação no broker.");
        else if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro não tratado.");
        else
            logger.LogInformation("Requisição recusada com status {Status}: {Motivo}", status, detalhe);

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Detail = detalhe }
        });
    }
}
