using ConexaoSolidaria.Identidade.Application.Exceptions;
using ConexaoSolidaria.Identidade.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace ConexaoSolidaria.Identidade.API.Middlewares;

public sealed class TratadorDeExcecoes(
    IProblemDetailsService problemDetailsService,
    ILogger<TratadorDeExcecoes> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // O middleware de exceções limpa o endpoint; sem ele a métrica HTTP perde a rota.
        httpContext.SetEndpoint(httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint);

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var (status, detalhe) = exception switch
        {
            RegraDeNegocioException => (StatusCodes.Status400BadRequest, exception.Message),
            EmailJaCadastradoException => (StatusCodes.Status409Conflict, exception.Message),
            BadHttpRequestException requisicao => (requisicao.StatusCode, "A requisição não pôde ser lida."),
            _ => (StatusCodes.Status500InternalServerError, "Ocorreu um erro interno. Tente novamente mais tarde.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro não tratado em {Metodo} {Rota}.",
                httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Status = status, Detail = detalhe }
        });
    }
}
