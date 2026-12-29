namespace ConexaoSolidaria.Campanhas.Application.Exceptions;

public sealed class MensageriaIndisponivelException(Exception causa)
    : Exception("Não foi possível registrar a doação agora. Tente novamente em instantes.", causa);
