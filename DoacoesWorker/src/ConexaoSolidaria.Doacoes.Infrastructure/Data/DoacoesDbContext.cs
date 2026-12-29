using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Doacoes.Infrastructure.Data;

/// <summary>Mapeia só as colunas usadas aqui. O esquema e as migrations pertencem à CampanhasAPI.</summary>
public sealed class DoacoesDbContext(DbContextOptions<DoacoesDbContext> options) : DbContext(options)
{
    public DbSet<CampanhaTotal> Campanhas => Set<CampanhaTotal>();
    public DbSet<Doacao> Doacoes => Set<Doacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CampanhaTotal>(entity =>
        {
            entity.ToTable("Campanhas");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.ValorTotalArrecadado).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Doacao>(entity =>
        {
            entity.ToTable("Doacoes");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Id).ValueGeneratedNever();
            entity.Property(d => d.Valor).HasPrecision(18, 2);
        });
    }
}

public sealed class CampanhaTotal
{
    public Guid Id { get; init; }
    public decimal ValorTotalArrecadado { get; init; }
}

public sealed class Doacao
{
    public Guid Id { get; init; }
    public Guid CampanhaId { get; init; }
    public Guid DoadorId { get; init; }
    public decimal Valor { get; init; }
    public DateTimeOffset RecebidaEm { get; init; }
    public DateTimeOffset ProcessadaEm { get; init; }
}
