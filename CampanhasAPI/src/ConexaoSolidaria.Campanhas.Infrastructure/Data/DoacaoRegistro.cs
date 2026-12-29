namespace ConexaoSolidaria.Campanhas.Infrastructure.Data;

/// <summary>
/// Existe apenas para que esta API, dona das migrations, crie a tabela. Quem grava é o DoacoesWorker.
/// </summary>
public sealed class DoacaoRegistro
{
    public Guid Id { get; private set; }
    public Guid CampanhaId { get; private set; }
    public Guid DoadorId { get; private set; }
    public decimal Valor { get; private set; }
    public DateTimeOffset RecebidaEm { get; private set; }
    public DateTimeOffset ProcessadaEm { get; private set; }
}
