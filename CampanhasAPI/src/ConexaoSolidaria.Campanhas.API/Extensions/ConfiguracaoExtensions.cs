namespace ConexaoSolidaria.Campanhas.API.Extensions;

public static class ConfiguracaoExtensions
{
    public static string ObterObrigatorio(this IConfiguration configuracao, string chave)
    {
        var valor = configuracao[chave];
        return string.IsNullOrWhiteSpace(valor)
            ? throw new InvalidOperationException($"Configuração obrigatória ausente: {chave}.")
            : valor;
    }
}
