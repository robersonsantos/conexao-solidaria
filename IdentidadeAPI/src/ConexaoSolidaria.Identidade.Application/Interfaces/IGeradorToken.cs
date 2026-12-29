using ConexaoSolidaria.Identidade.Domain.Entities;

namespace ConexaoSolidaria.Identidade.Application.Interfaces;

public interface IGeradorToken
{
    (string Token, DateTimeOffset ExpiraEm) Gerar(Usuario usuario);
}
