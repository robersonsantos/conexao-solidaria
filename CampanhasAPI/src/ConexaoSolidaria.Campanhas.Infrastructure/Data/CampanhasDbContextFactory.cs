using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ConexaoSolidaria.Campanhas.Infrastructure.Data;

/// <summary>Usada só pelo dotnet-ef para gerar migrations; não abre conexão nem contém credencial.</summary>
public sealed class CampanhasDbContextFactory : IDesignTimeDbContextFactory<CampanhasDbContext>
{
    public CampanhasDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CampanhasDbContext>()
            .UseSqlServer("Server=localhost;Database=ConexaoSolidaria_Campanhas")
            .Options);
}
