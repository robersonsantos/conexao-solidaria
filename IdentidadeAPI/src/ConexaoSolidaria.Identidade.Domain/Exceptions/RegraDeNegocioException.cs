namespace ConexaoSolidaria.Identidade.Domain.Exceptions;

/// <summary>Violação de regra de negócio. A mensagem é devolvida ao cliente e não pode conter dados pessoais.</summary>
public sealed class RegraDeNegocioException(string mensagem) : Exception(mensagem);
