namespace ConexaoSolidaria.Campanhas.Domain.Exceptions;

/// <summary>O estado atual da campanha não permite doações. A mensagem é segura para o cliente.</summary>
public sealed class CampanhaIndisponivelException(string mensagem) : Exception(mensagem);
