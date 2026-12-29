namespace ConexaoSolidaria.Identidade.Domain.Interfaces;

public interface IHashSenha
{
    string Gerar(string senha);

    /// <summary>
    /// Confere a senha. Com <paramref name="hash"/> nulo devolve <c>false</c>, mas gasta o mesmo tempo de uma
    /// verificação real, para que o login não revele quais e-mails existem.
    /// </summary>
    bool Verificar(string senha, string? hash);
}
