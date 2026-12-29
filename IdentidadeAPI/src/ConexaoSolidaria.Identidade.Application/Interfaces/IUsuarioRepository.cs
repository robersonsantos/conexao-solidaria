using ConexaoSolidaria.Identidade.Application.Exceptions;
using ConexaoSolidaria.Identidade.Domain.Entities;

namespace ConexaoSolidaria.Identidade.Application.Interfaces;

public interface IUsuarioRepository
{
    Task<Usuario?> BuscarPorEmailAsync(string emailNormalizado, CancellationToken cancellationToken);
    Task<Usuario?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> EmailExisteAsync(string emailNormalizado, CancellationToken cancellationToken);

    /// <exception cref="EmailJaCadastradoException">O índice único de e-mail recusou a gravação.</exception>
    Task AdicionarAsync(Usuario usuario, CancellationToken cancellationToken);
}
