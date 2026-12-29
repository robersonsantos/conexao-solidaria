using System.Globalization;
using System.Text;
using ConexaoSolidaria.Identidade.Infrastructure.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ConexaoSolidaria.Identidade.Infrastructure.Seguranca;

public sealed class JwtOpcoes
{
    private const int TamanhoMinimoChave = 32;

    public required SymmetricSecurityKey Chave { get; init; }
    public required string Emissor { get; init; }
    public required string Audiencia { get; init; }
    public required TimeSpan Expiracao { get; init; }

    public static JwtOpcoes Carregar(IConfiguration configuration)
    {
        var chave = Encoding.UTF8.GetBytes(configuration.ObterObrigatorio("Jwt:Chave"));
        if (chave.Length < TamanhoMinimoChave)
            throw new InvalidOperationException($"Jwt__Chave deve ter no mínimo {TamanhoMinimoChave} bytes.");

        if (!int.TryParse(configuration.ObterObrigatorio("Jwt:ExpiracaoHoras"), NumberStyles.None, CultureInfo.InvariantCulture, out var horas)
            || horas is < 1 or > 24)
            throw new InvalidOperationException("Jwt__ExpiracaoHoras deve ser um número inteiro entre 1 e 24.");

        return new JwtOpcoes
        {
            Chave = new SymmetricSecurityKey(chave),
            Emissor = configuration.ObterObrigatorio("Jwt:Emissor"),
            Audiencia = configuration.ObterObrigatorio("Jwt:Audiencia"),
            Expiracao = TimeSpan.FromHours(horas)
        };
    }
}
