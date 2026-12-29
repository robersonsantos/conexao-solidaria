namespace ConexaoSolidaria.Doacoes.Application.Exceptions;

public sealed class CampanhaNaoEncontradaException(Guid campanhaId)
    : Exception($"Campanha {campanhaId} não encontrada.");
