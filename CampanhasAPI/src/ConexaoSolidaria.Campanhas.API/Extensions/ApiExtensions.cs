using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ConexaoSolidaria.Campanhas.API.Extensions;

public static class ApiExtensions
{
    private static readonly Dictionary<int, string> Titulos = new()
    {
        [StatusCodes.Status400BadRequest] = "Dados inválidos",
        [StatusCodes.Status401Unauthorized] = "Autenticação necessária",
        [StatusCodes.Status403Forbidden] = "Acesso negado",
        [StatusCodes.Status404NotFound] = "Recurso não encontrado",
        [StatusCodes.Status405MethodNotAllowed] = "Método não permitido",
        [StatusCodes.Status409Conflict] = "Operação não permitida no estado atual",
        [StatusCodes.Status415UnsupportedMediaType] = "Formato de conteúdo não suportado",
        [StatusCodes.Status500InternalServerError] = "Erro interno",
        [StatusCodes.Status503ServiceUnavailable] = "Serviço temporariamente indisponível"
    };

    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = contexto =>
        {
            if (Titulos.TryGetValue(contexto.ProblemDetails.Status ?? 0, out var titulo))
                contexto.ProblemDetails.Title = titulo;
        });

        services.AddControllers()
            .AddJsonOptions(options =>
            {
                ConfigurarJson(options.JsonSerializerOptions);
                options.AllowInputFormatterExceptionMessages = false;
            })
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ResponderEntradaInvalida);

        // O gerador OpenAPI lê estas opções, não as do MVC.
        services.ConfigureHttpJsonOptions(options => ConfigurarJson(options.SerializerOptions));

        return services;
    }

    private static void ConfigurarJson(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
    }

    /// <summary>
    /// Falhas do desserializador (chave vazia ou "$.campo") vêm em inglês e acompanhadas de erros derivados;
    /// quando existem, só elas são devolvidas, com mensagem em português.
    /// </summary>
    private static BadRequestObjectResult ResponderEntradaInvalida(ActionContext contexto)
    {
        var erros = new ModelStateDictionary();
        var entradasComErro = contexto.ModelState.Where(e => e.Value?.Errors.Count > 0).ToList();
        var errosDeJson = entradasComErro.Where(e => e.Key.Length == 0 || e.Key.StartsWith('$')).ToList();

        foreach (var (chave, _) in errosDeJson)
        {
            var campo = chave.TrimStart('$').TrimStart('.');
            erros.AddModelError(campo, campo.Length == 0
                ? "Informe um corpo JSON válido."
                : "Valor inválido ou em formato incorreto.");
        }

        if (errosDeJson.Count == 0)
        {
            foreach (var (chave, entrada) in entradasComErro)
                foreach (var erro in entrada!.Errors)
                    erros.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(chave), erro.ErrorMessage);
        }

        var fabrica = contexto.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problema = fabrica.CreateValidationProblemDetails(contexto.HttpContext, erros, StatusCodes.Status400BadRequest);
        return new BadRequestObjectResult(problema) { ContentTypes = { "application/problem+json" } };
    }
}
