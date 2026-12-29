using ConexaoSolidaria.Doacoes.Application.Interfaces;
using ConexaoSolidaria.Doacoes.Application.Services;
using ConexaoSolidaria.Doacoes.Infrastructure;
using ConexaoSolidaria.Doacoes.Infrastructure.Data;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);
var configuracao = builder.Configuration;

string Obrigatorio(string chave) =>
    configuracao[chave] is { } valor && !string.IsNullOrWhiteSpace(valor)
        ? valor
        : throw new InvalidOperationException($"Configuração obrigatória ausente: {chave}.");

builder.Services.AddPersistencia(Obrigatorio("ConnectionStrings:Campanhas"));
builder.Services.AddAuditoria(Obrigatorio("MongoDb:ConnectionString"), Obrigatorio("MongoDb:Database"));
builder.Services.AddMensageria(Obrigatorio("RabbitMQ:Host"), Obrigatorio("RabbitMQ:Usuario"), Obrigatorio("RabbitMQ:Senha"));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IProcessadorDeDoacoes, ProcessadorDeDoacoes>();

// O check do broker é registrado pelo próprio MassTransit.
builder.Services.AddHealthChecks().AddDbContextCheck<DoacoesDbContext>("banco");

// O host web existe só para expor saúde e métricas; o trabalho chega pela fila.
var app = builder.Build();

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapMetrics();

await app.RunAsync();
