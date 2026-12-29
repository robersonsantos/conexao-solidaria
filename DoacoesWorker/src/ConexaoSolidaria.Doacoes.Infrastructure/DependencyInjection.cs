using ConexaoSolidaria.Contratos.Eventos;
using ConexaoSolidaria.Doacoes.Application.Interfaces;
using ConexaoSolidaria.Doacoes.Infrastructure.Auditoria;
using ConexaoSolidaria.Doacoes.Infrastructure.Data;
using ConexaoSolidaria.Doacoes.Infrastructure.Messaging;
using ConexaoSolidaria.Doacoes.Infrastructure.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace ConexaoSolidaria.Doacoes.Infrastructure;

public static class DependencyInjection
{
    private const string ExchangeDoacaoRecebida = "conexao.doacao-recebida";
    private const string FilaProcessarDoacoes = "conexao.doacoes.processar";

    public static IServiceCollection AddPersistencia(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<DoacoesDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(3), errorNumbersToAdd: null)));

        services.AddScoped<IDoacaoRepository, DoacaoRepository>();
        return services;
    }

    public static IServiceCollection AddAuditoria(this IServiceCollection services, string connectionString, string banco)
    {
        var configuracoes = MongoClientSettings.FromConnectionString(connectionString);
        configuracoes.ServerSelectionTimeout = TimeSpan.FromSeconds(5);

        services.AddSingleton<IMongoClient>(_ => new MongoClient(configuracoes));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(banco));
        services.AddSingleton<IAuditoriaRepository, AuditoriaRepository>();
        services.AddHealthChecks().AddCheck<MongoHealthCheck>("auditoria");
        return services;
    }

    public static IServiceCollection AddMensageria(this IServiceCollection services, string host, string usuario, string senha)
    {
        services.AddSingleton<IDoacaoMetricas>(new DoacaoMetricas());

        services.AddMassTransit(x =>
        {
            x.DisableUsageTelemetry();
            x.AddConsumer<DoacaoRecebidaConsumer>();

            x.UsingRabbitMq((contexto, cfg) =>
            {
                cfg.Host(host, "/", h =>
                {
                    h.Username(usuario);
                    h.Password(senha);
                });

                cfg.Message<DoacaoRecebidaEvent>(m => m.SetEntityName(ExchangeDoacaoRecebida));

                cfg.ReceiveEndpoint(FilaProcessarDoacoes, e =>
                {
                    e.PrefetchCount = 16;
                    e.ConcurrentMessageLimit = 8;
                    e.UseMessageRetry(r => r.Intervals(DoacaoRecebidaConsumer.Intervalos));
                    e.ConfigureConsumer<DoacaoRecebidaConsumer>(contexto);
                });
            });
        });

        return services;
    }
}
