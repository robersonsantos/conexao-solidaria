using ConexaoSolidaria.Identidade.Domain.Entities;
using ConexaoSolidaria.Identidade.Domain.Validacoes;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Identidade.Infrastructure.Data;

public sealed class IdentidadeDbContext(DbContextOptions<IdentidadeDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuarios");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Id).ValueGeneratedNever();
            entity.Property(u => u.NomeCompleto).HasMaxLength(Usuario.NomeMaximo);
            entity.Property(u => u.Email).HasMaxLength(Email.TamanhoMaximo);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Cpf).HasMaxLength(11).IsUnicode(false).IsFixedLength();
            entity.Property(u => u.SenhaHash).HasMaxLength(60).IsUnicode(false).IsFixedLength();
            entity.Property(u => u.Perfil).HasConversion<string>().HasMaxLength(20);
        });
    }
}
