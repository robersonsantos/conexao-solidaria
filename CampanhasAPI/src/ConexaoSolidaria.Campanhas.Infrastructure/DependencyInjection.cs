using ConexaoSolidaria.Campanhas.Application.Interfaces;
using ConexaoSolidaria.Campanhas.Infrastructure.Data;
using ConexaoSolidaria.Campanhas.Infrastructure.Messaging;
using ConexaoSolidaria.Campanhas.Infrastructure.Repositories;
using ConexaoSolidaria.Contratos.Eventos;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConexaoSolidaria.Campanhas.Infrastructure;

public static class DependencyInjection
{
    private const string ExchangeDoacaoRecebida = "conexao.doacao-recebida";
    private const string FilaProcessarDoacoes = "conexao.doacoes.processar";

    public static IServiceCollection AddPersistencia(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CampanhasDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(3), errorNumbersToAdd: null)));

        services.AddScoped<ICampanhaRepository, CampanhaRepository>();
        return services;
    }

    public static IServiceCollection AddMensageria(this IServiceCollection services, string host, string usuario, string senha)
    {
        services.AddSingleton(new DoacaoMetricas());
        services.AddScoped<IDoacaoPublisher, DoacaoPublisher>();

        services.AddSingleton(_ => new BrokerHealthCheck(host, usuario, senha));
        services.AddHealthChecks().AddCheck<BrokerHealthCheck>("broker");

        services.AddMassTransit(x =>
        {
            x.DisableUsageTelemetry();

            x.UsingRabbitMq((_, cfg) =>
            {
                cfg.Host(host, "/", h =>
                {
                    h.Username(usuario);
                    h.Password(senha);
                });

                cfg.Message<DoacaoRecebidaEvent>(m => m.SetEntityName(ExchangeDoacaoRecebida));

                // O vínculo parte da exchange do evento: sem ele, doações publicadas antes da primeira subida do
                // DoacoesWorker seriam descartadas pelo broker. A fila tem os mesmos argumentos do receive endpoint.
                cfg.Publish<DoacaoRecebidaEvent>(p => p.BindQueue(ExchangeDoacaoRecebida, FilaProcessarDoacoes));
            });
        });

        return services;
    }
}
