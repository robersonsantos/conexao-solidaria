namespace ConexaoSolidaria.Identidade.Application.Interfaces;

public interface IGestorInicialService
{
    /// <summary>Cria o gestor da ONG se ainda não existir. Pode ser chamado a cada subida e por várias réplicas.</summary>
    Task GarantirAsync(string nome, string email, string senha, CancellationToken cancellationToken);
}
