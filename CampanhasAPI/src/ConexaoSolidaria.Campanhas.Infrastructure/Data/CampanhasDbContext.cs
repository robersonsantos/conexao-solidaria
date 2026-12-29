using ConexaoSolidaria.Campanhas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ConexaoSolidaria.Campanhas.Infrastructure.Data;

public sealed class CampanhasDbContext(DbContextOptions<CampanhasDbContext> options) : DbContext(options)
{
    public DbSet<Campanha> Campanhas => Set<Campanha>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Campanha>(entity =>
        {
            entity.ToTable("Campanhas");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedNever();
            entity.Property(c => c.Titulo).IsRequired().HasMaxLength(Campanha.TamanhoMaximoTitulo);
            entity.Property(c => c.Descricao).IsRequired().HasMaxLength(Campanha.TamanhoMaximoDescricao);
            entity.Property(c => c.MetaFinanceira).HasPrecision(18, 2);
            entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

            // Fora de qualquer UPDATE do EF: a soma é feita pelo DoacoesWorker e não pode ser sobrescrita por uma edição.
            entity.Property(c => c.ValorTotalArrecadado)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m)
                .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        });

        modelBuilder.Entity<DoacaoRegistro>(entity =>
        {
            entity.ToTable("Doacoes");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Id).ValueGeneratedNever();
            entity.Property(d => d.Valor).HasPrecision(18, 2);
            entity.HasOne<Campanha>()
                .WithMany()
                .HasForeignKey(d => d.CampanhaId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
