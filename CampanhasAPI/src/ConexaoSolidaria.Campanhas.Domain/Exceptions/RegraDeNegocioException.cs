namespace ConexaoSolidaria.Campanhas.Domain.Exceptions;

/// <summary>Dado que viola uma regra de negócio. A mensagem é segura para o cliente.</summary>
public sealed class RegraDeNegocioException(string mensagem) : Exception(mensagem);
