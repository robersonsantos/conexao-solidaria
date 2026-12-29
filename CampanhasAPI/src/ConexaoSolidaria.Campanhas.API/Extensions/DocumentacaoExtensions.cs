using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace ConexaoSolidaria.Campanhas.API.Extensions;

public static class DocumentacaoExtensions
{
    private const string EsquemaBearer = "Bearer";

    private const string PaginaSwagger = """
        <!DOCTYPE html>
        <html lang="pt-BR">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>Conexão Solidária - Campanhas API</title>
          <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/swagger-ui-dist@5.36.0/swagger-ui.css"
                integrity="sha384-z/AtSaOHGn5MJ5auAHXUypohywlIWLBZo1jeGmhdpVIbCnFhxAH92cwdV41oyINc" crossorigin="anonymous">
        </head>
        <body>
          <div id="swagger-ui"></div>
          <script src="https://cdn.jsdelivr.net/npm/swagger-ui-dist@5.36.0/swagger-ui-bundle.js"
                  integrity="sha384-fUpRgC19yPykTqzdrUbdAg8NTiu16NEKf9U12J+IJWCg8/1mEI8f2+PEIz60Wyd+" crossorigin="anonymous"></script>
          <script>
            SwaggerUIBundle({ url: '/docs/campanhas/v1.json', dom_id: '#swagger-ui', persistAuthorization: true });
          </script>
        </body>
        </html>
        """;

    public static IServiceCollection AddDocumentacao(this IServiceCollection services) =>
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer((documento, _, _) =>
            {
                documento.Info = new OpenApiInfo
                {
                    Title = "Conexão Solidária - Campanhas API",
                    Version = "v1",
                    Description = "Gestão de campanhas, painel público de transparência e recebimento de doações."
                };
                documento.Servers = [new OpenApiServer { Url = "/" }];
                documento.AddComponent<IOpenApiSecurityScheme>(EsquemaBearer, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Token obtido em POST /api/autenticacao, na Identidade API."
                });
                RemoverNuloDosCamposObrigatorios(documento);
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operacao, contexto, _) =>
            {
                if (!contexto.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
                {
                    operacao.Security =
                    [
                        new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference(EsquemaBearer, contexto.Document)] = []
                        }
                    ];
                }

                return Task.CompletedTask;
            });
        });

    /// <summary>
    /// Os DTOs de entrada usam tipos anuláveis para que [Required] detecte a ausência do campo, mas a API não aceita null.
    /// </summary>
    private static void RemoverNuloDosCamposObrigatorios(OpenApiDocument documento)
    {
        foreach (var schema in documento.Components?.Schemas?.Values ?? [])
        {
            if (schema.Properties is null)
                continue;

            foreach (var campo in schema.Required ?? new HashSet<string>())
            {
                if (!schema.Properties.TryGetValue(campo, out var propriedade) || propriedade is not OpenApiSchema alvo)
                    continue;

                if (alvo.OneOf is { Count: 2 } opcoes && opcoes.Any(o => o.Type == JsonSchemaType.Null))
                    schema.Properties[campo] = opcoes.First(o => o.Type != JsonSchemaType.Null);
                else
                    alvo.Type &= ~JsonSchemaType.Null;
            }
        }
    }

    public static void MapDocumentacao(this WebApplication app)
    {
        app.MapOpenApi("/docs/campanhas/{documentName}.json").AllowAnonymous();
        app.MapGet("/docs/campanhas", () => Results.Content(PaginaSwagger, "text/html; charset=utf-8"))
            .AllowAnonymous()
            .ExcludeFromDescription();
    }
}
