using Microsoft.Extensions.Configuration;

namespace ConexaoSolidaria.Identidade.Infrastructure.Extensions;

public static class ConfiguracaoExtensions
{
    public static string ObterObrigatorio(this IConfiguration configuration, string chave)
    {
        var valor = configuration[chave];
        return string.IsNullOrWhiteSpace(valor)
            ? throw new InvalidOperationException($"Configuração obrigatória ausente: {chave.Replace(":", "__")}.")
            : valor;
    }
}
