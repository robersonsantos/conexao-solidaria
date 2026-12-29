using ConexaoSolidaria.Contratos.Eventos;

namespace ConexaoSolidaria.Campanhas.Application.Interfaces;

public interface IDoacaoPublisher
{
    /// <summary>
    /// Retorna somente depois que o broker confirma o recebimento; se isso não ocorrer dentro do limite,
    /// lança <see cref="Exceptions.MensageriaIndisponivelException"/>.
    /// </summary>
    Task PublicarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken);
}
