using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ConexaoSolidaria.Identidade.Infrastructure.Data;

/// <summary>Usada só pelo <c>dotnet ef migrations</c>, que não precisa de conexão com o banco.</summary>
public sealed class IdentidadeDbContextFactory : IDesignTimeDbContextFactory<IdentidadeDbContext>
{
    public IdentidadeDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<IdentidadeDbContext>().UseSqlServer().Options);
}
