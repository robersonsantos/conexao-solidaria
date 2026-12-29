using ConexaoSolidaria.Identidade.Application.Exceptions;
using ConexaoSolidaria.Identidade.Application.Interfaces;
using ConexaoSolidaria.Identidade.Domain.Entities;
using ConexaoSolidaria.Identidade.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Identidade.Infrastructure.Repositories;

public sealed class UsuarioRepository(IdentidadeDbContext context) : IUsuarioRepository
{
    private const int IndiceUnicoViolado = 2601;

    public Task<Usuario?> BuscarPorEmailAsync(string emailNormalizado, CancellationToken cancellationToken) =>
        context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == emailNormalizado, cancellationToken);

    public Task<Usuario?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<bool> EmailExisteAsync(string emailNormalizado, CancellationToken cancellationToken) =>
        context.Usuarios.AnyAsync(u => u.Email == emailNormalizado, cancellationToken);

    public async Task AdicionarAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        context.Usuarios.Add(usuario);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: IndiceUnicoViolado })
        {
            context.Entry(usuario).State = EntityState.Detached;
            throw new EmailJaCadastradoException();
        }
    }
}
