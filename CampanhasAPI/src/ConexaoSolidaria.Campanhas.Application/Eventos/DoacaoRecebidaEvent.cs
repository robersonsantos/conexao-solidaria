// Contrato duplicado no DoacoesWorker: o MassTransit identifica a mensagem pelo namespace e nome.
namespace ConexaoSolidaria.Contratos.Eventos;

public sealed record DoacaoRecebidaEvent(Guid DoacaoId, Guid CampanhaId, Guid DoadorId, decimal Valor, DateTimeOffset RecebidaEm);
