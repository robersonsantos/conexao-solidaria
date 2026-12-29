using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace ConexaoSolidaria.Campanhas.API.Extensions;

public static class Perfis
{
    public const string GestorOng = "GestorONG";
    public const string Doador = "Doador";
}

public static class AutenticacaoExtensions
{
    private const int TamanhoMinimoDaChave = 32;

    /// <summary>Apenas valida os tokens, que são emitidos pela IdentidadeAPI.</summary>
    public static IServiceCollection AddAutenticacaoJwt(this IServiceCollection services, IConfiguration configuracao)
    {
        var chave = Encoding.UTF8.GetBytes(configuracao.ObterObrigatorio("Jwt:Chave"));
        if (chave.Length < TamanhoMinimoDaChave)
            throw new InvalidOperationException($"Jwt:Chave deve ter no mínimo {TamanhoMinimoDaChave} bytes.");

        var emissor = configuracao.ObterObrigatorio("Jwt:Emissor");
        var audiencia = configuracao.ObterObrigatorio("Jwt:Audiencia");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(chave),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidIssuer = emissor,
                    ValidAudience = audiencia,
                    ClockSkew = TimeSpan.Zero,
                    RoleClaimType = "role",
                    NameClaimType = "sub"
                };
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }
}
