using ConexaoSolidaria.Identidade.API.Middlewares;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ConexaoSolidaria.Identidade.API.Extensions;

public static class ErrosExtensions
{
    public static IServiceCollection AddErros(this IServiceCollection services)
    {
        services.AddExceptionHandler<TratadorDeExcecoes>();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = contexto =>
            contexto.ProblemDetails.Title = contexto.ProblemDetails.Status switch
            {
                StatusCodes.Status400BadRequest => "Requisição inválida",
                StatusCodes.Status401Unauthorized => "Não autenticado",
                StatusCodes.Status403Forbidden => "Acesso negado",
                StatusCodes.Status404NotFound => "Não encontrado",
                StatusCodes.Status409Conflict => "Conflito",
                StatusCodes.Status500InternalServerError => "Erro interno",
                _ => contexto.ProblemDetails.Title
            });

        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = contexto =>
            {
                var erros = new ModelStateDictionary();
                foreach (var (campo, entrada) in contexto.ModelState)
                    foreach (var erro in entrada.Errors)
                        erros.AddModelError(campo, string.IsNullOrEmpty(erro.ErrorMessage)
                            ? "O valor informado é inválido."
                            : erro.ErrorMessage);

                var problema = contexto.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
                    .CreateValidationProblemDetails(contexto.HttpContext, erros, StatusCodes.Status400BadRequest);
                return new BadRequestObjectResult(problema) { ContentTypes = { "application/problem+json" } };
            });

        return services;
    }
}
