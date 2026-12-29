using ConexaoSolidaria.Contratos.Eventos;

namespace ConexaoSolidaria.Doacoes.Application.Interfaces;

public interface IAuditoriaRepository
{
    /// <summary>Grava ou regrava o registro da doação; repetir a chamada não gera duplicidade.</summary>
    Task SalvarAsync(DoacaoRecebidaEvent evento, DateTimeOffset processadaEm, CancellationToken cancellationToken);
}
