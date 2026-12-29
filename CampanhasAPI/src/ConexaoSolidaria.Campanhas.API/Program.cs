using ConexaoSolidaria.Campanhas.API.Extensions;
using ConexaoSolidaria.Campanhas.API.Middlewares;
using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Campanhas.Application.Services;
using ConexaoSolidaria.Campanhas.Infrastructure;
using ConexaoSolidaria.Campanhas.Infrastructure.Data;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);
var configuracao = builder.Configuration;

builder.Services.AddApi();
builder.Services.AddDocumentacao();
builder.Services.AddAutenticacaoJwt(configuracao);

builder.Services.AddPersistencia(configuracao.ObterObrigatorio("ConnectionStrings:Campanhas"));
builder.Services.AddMensageria(
    configuracao.ObterObrigatorio("RabbitMQ:Host"),
    configuracao.ObterObrigatorio("RabbitMQ:Usuario"),
    configuracao.ObterObrigatorio("RabbitMQ:Senha"));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICampanhaService, CampanhaService>();
builder.Services.AddScoped<IDoacaoService, DoacaoService>();

builder.Services.AddExceptionHandler<TratadorDeExcecoes>();

// O check do broker é registrado em AddMensageria.
builder.Services.AddHealthChecks().AddDbContextCheck<CampanhasDbContext>("banco");

var app = builder.Build();

// Antes do tratamento de exceções, para medir o status final da resposta.
app.UseHttpMetrics();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapDocumentacao();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapMetrics().AllowAnonymous();

await app.AplicarMigrationsAsync();
await app.RunAsync();
