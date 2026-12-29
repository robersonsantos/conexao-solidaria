using ConexaoSolidaria.Contratos.Eventos;

namespace ConexaoSolidaria.Doacoes.Application.Interfaces;

public interface IProcessadorDeDoacoes
{
    /// <returns>Verdadeiro se a doação foi somada agora; falso se já constava como processada.</returns>
    Task<bool> ProcessarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken);
}
