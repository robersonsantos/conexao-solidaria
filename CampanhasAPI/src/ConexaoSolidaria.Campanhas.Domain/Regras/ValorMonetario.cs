using ConexaoSolidaria.Campanhas.Domain.Exceptions;

namespace ConexaoSolidaria.Campanhas.Domain.Regras;

public static class ValorMonetario
{
    public const decimal Maximo = 999_999_999.99m;

    public static void Garantir(decimal valor, string descricao)
    {
        if (valor <= 0)
            throw new RegraDeNegocioException($"{descricao} deve ser maior que zero.");

        if (valor > Maximo)
            throw new RegraDeNegocioException($"{descricao} deve ser de no máximo 999.999.999,99.");

        if (decimal.Round(valor, 2) != valor)
            throw new RegraDeNegocioException($"{descricao} deve ter no máximo 2 casas decimais.");
    }
}
