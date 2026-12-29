using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace ConexaoSolidaria.Identidade.API.Extensions;

public static class DocumentacaoExtensions
{
    private const string Esquema = "Bearer";

    // Os atributos integrity garantem que o navegador só execute os arquivos conferidos desta versão.
    private const string PaginaSwagger = """
        <!DOCTYPE html>
        <html lang="pt-BR">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>Identidade API — Conexão Solidária</title>
          <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/swagger-ui-dist@5.36.0/swagger-ui.css"
                integrity="sha384-z/AtSaOHGn5MJ5auAHXUypohywlIWLBZo1jeGmhdpVIbCnFhxAH92cwdV41oyINc" crossorigin="anonymous">
        </head>
        <body>
          <div id="swagger-ui"></div>
          <script src="https://cdn.jsdelivr.net/npm/swagger-ui-dist@5.36.0/swagger-ui-bundle.js"
                  integrity="sha384-fUpRgC19yPykTqzdrUbdAg8NTiu16NEKf9U12J+IJWCg8/1mEI8f2+PEIz60Wyd+" crossorigin="anonymous"></script>
          <script>SwaggerUIBundle({ url: '/docs/identidade/v1.json', dom_id: '#swagger-ui' });</script>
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
                    Title = "Conexão Solidária — Identidade API",
                    Version = "v1",
                    Description = "Autenticação e cadastro de doadores."
                };
                documento.Servers = [new OpenApiServer { Url = "/" }];
                documento.Components ??= new OpenApiComponents();
                documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                documento.Components.SecuritySchemes[Esquema] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Token obtido em POST /api/autenticacao."
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operacao, contexto, _) =>
            {
                if (!contexto.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
                    operacao.Security =
                        [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(Esquema, contexto.Document)] = [] }];
                return Task.CompletedTask;
            });
        });

    public static void MapDocumentacao(this WebApplication app)
    {
        app.MapOpenApi("/docs/identidade/{documentName}.json").AllowAnonymous();
        app.MapGet("/docs/identidade", () => Results.Content(PaginaSwagger, "text/html; charset=utf-8"))
            .AllowAnonymous()
            .ExcludeFromDescription();
    }
}
