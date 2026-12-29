namespace ConexaoSolidaria.Identidade.Application.Exceptions;

public sealed class EmailJaCadastradoException() : Exception("Já existe um usuário cadastrado com este e-mail.");
