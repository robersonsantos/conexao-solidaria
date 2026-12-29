using System.Text.Json;
using System.Text.Json.Serialization;
using ConexaoSolidaria.Identidade.API.Extensions;
using ConexaoSolidaria.Identidade.API.Middlewares;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Application.Services;
using ConexaoSolidaria.Identidade.Infrastructure.Data;
using ConexaoSolidaria.Identidade.Infrastructure.Extensions;
using ConexaoSolidaria.Identidade.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Lidas antes de tudo: sem elas a aplicação não sobe.
var jwtOpcoes = JwtOpcoes.Carregar(builder.Configuration);
var gestorNome = builder.Configuration.ObterObrigatorio("Gestor:Nome");
var gestorEmail = builder.Configuration.ObterObrigatorio("Gestor:Email");
var gestorSenha = builder.Configuration.ObterObrigatorio("Gestor:Senha");

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 32 * 1024;
});

builder.Services
    .AddControllers(options =>
    {
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
        options.ModelBindingMessageProvider.SetMissingRequestBodyRequiredValueAccessor(
            () => "O corpo da requisição é obrigatório.");
    })
    .AddJsonOptions(options =>
    {
        // A mensagem do desserializador revela nomes de tipos internos.
        options.AllowInputFormatterExceptionMessages = false;
        ConfigurarJson(options.JsonSerializerOptions);
    });

// O gerador do documento OpenAPI usa estas opções, e não as do MVC.
builder.Services.ConfigureHttpJsonOptions(options => ConfigurarJson(options.SerializerOptions));

builder.Services.AddErros();
builder.Services.AddAutenticacaoJwt(jwtOpcoes);
builder.Services.AddDocumentacao();

builder.Services.AddInfraestrutura(builder.Configuration, jwtOpcoes);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();
builder.Services.AddScoped<IDoadorService, DoadorService>();
builder.Services.AddScoped<IGestorInicialService, GestorInicialService>();

builder.Services.AddHealthChecks().AddDbContextCheck<IdentidadeDbContext>("banco");
builder.Services.Configure<HealthCheckServiceOptions>(options =>
{
    // Sem limite, as novas tentativas do EF deixariam a probe pendurada com o banco fora do ar.
    foreach (var registro in options.Registrations)
        registro.Timeout = TimeSpan.FromSeconds(3);
});

var app = builder.Build();

// Antes do tratamento de exceções, para registrar o status final.
app.UseHttpMetrics();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapDocumentacao();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous();
app.MapMetrics().AllowAnonymous();

var encerramento = app.Lifetime.ApplicationStopping;
await app.Services.AplicarMigrationsAsync(encerramento);
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<IGestorInicialService>()
        .GarantirAsync(gestorNome, gestorEmail, gestorSenha, encerramento);
}

await app.RunAsync();

static void ConfigurarJson(JsonSerializerOptions options)
{
    options.NumberHandling = JsonNumberHandling.Strict;
    options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
}
