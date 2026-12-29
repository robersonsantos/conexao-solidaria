using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ConexaoSolidaria.Identidade.Infrastructure.Seguranca;

public sealed class GeradorTokenJwt(JwtOpcoes opcoes, TimeProvider timeProvider) : IGeradorToken
{
    // Sem "nbf": com ClockSkew zero, um relógio atrasado em outro serviço recusaria tokens recém-emitidos.
    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };

    public (string Token, DateTimeOffset ExpiraEm) Gerar(Usuario usuario)
    {
        // A claim "exp" tem precisão de segundos; o valor devolvido ao cliente precisa ser o mesmo.
        var expiraEm = DateTimeOffset.FromUnixTimeSeconds(
            timeProvider.GetUtcNow().Add(opcoes.Expiracao).ToUnixTimeSeconds());

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = opcoes.Emissor,
            Audience = opcoes.Audiencia,
            Expires = expiraEm.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = usuario.Id.ToString(),
                [JwtRegisteredClaimNames.Email] = usuario.Email,
                ["role"] = usuario.Perfil.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
            },
            SigningCredentials = new SigningCredentials(opcoes.Chave, SecurityAlgorithms.HmacSha256)
        });

        return (token, expiraEm);
    }
}
