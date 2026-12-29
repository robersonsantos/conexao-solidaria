namespace ConexaoSolidaria.Doacoes.Application.Interfaces;

public interface IDoacaoMetricas
{
    void RegistrarSucesso(decimal valor);
    void RegistrarDuplicada();
    void RegistrarErro();
}
