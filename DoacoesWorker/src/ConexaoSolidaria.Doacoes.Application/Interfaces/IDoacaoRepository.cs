using ConexaoSolidaria.Contratos.Eventos;

namespace ConexaoSolidaria.Doacoes.Application.Interfaces;

/// <param name="Nova">Falso quando a doação já havia sido somada em uma entrega anterior.</param>
/// <param name="ProcessadaEm">Momento em que a doação foi somada pela primeira vez.</param>
public sealed record RegistroDoacao(bool Nova, DateTimeOffset ProcessadaEm);

public interface IDoacaoRepository
{
    /// <summary>Soma o valor na campanha e registra a doação na mesma transação, uma única vez por doação.</summary>
    Task<RegistroDoacao> RegistrarAsync(DoacaoRecebidaEvent evento, DateTimeOffset processadaEm, CancellationToken cancellationToken);
}
