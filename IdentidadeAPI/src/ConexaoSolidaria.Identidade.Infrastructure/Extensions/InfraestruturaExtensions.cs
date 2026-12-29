using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Interfaces;
using ConexaoSolidaria.Identidade.Infrastructure.Data;
using ConexaoSolidaria.Identidade.Infrastructure.Repositories;
using ConexaoSolidaria.Identidade.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ConexaoSolidaria.Identidade.Infrastructure.Extensions;

public static class InfraestruturaExtensions
{
    public static IServiceCollection AddInfraestrutura(
        this IServiceCollection services, IConfiguration configuration, JwtOpcoes jwtOpcoes)
    {
        var connectionString = configuration.ObterObrigatorio("ConnectionStrings:Identidade");

        services.AddDbContext<IdentidadeDbContext>(options => options
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(
                maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null))
            // A mensagem do SQL Server para índice único violado contém o e-mail; ela não pode ir para o log.
            .ConfigureWarnings(w => w.Ignore(CoreEventId.SaveChangesFailed)));

        services.AddSingleton(jwtOpcoes);
        services.AddSingleton<IHashSenha, HashSenhaBcrypt>();
        services.AddSingleton<IGeradorToken, GeradorTokenJwt>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();

        return services;
    }
}
