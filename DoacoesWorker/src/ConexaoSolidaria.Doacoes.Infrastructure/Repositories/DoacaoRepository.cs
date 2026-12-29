using ConexaoSolidaria.Contratos.Eventos;
using ConexaoSolidaria.Doacoes.Application.Exceptions;
using ConexaoSolidaria.Doacoes.Application.Interfaces;
using ConexaoSolidaria.Doacoes.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Doacoes.Infrastructure.Repositories;

public sealed class DoacaoRepository(DoacoesDbContext db) : IDoacaoRepository
{
    public Task<RegistroDoacao> RegistrarAsync(DoacaoRecebidaEvent evento, DateTimeOffset processadaEm, CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transacao = await db.Database.BeginTransactionAsync(cancellationToken);

            // O UPDATE vem primeiro porque trava a linha da campanha: entregas simultâneas da mesma doação
            // passam a ser avaliadas uma por vez, e a segunda enxerga o registro da primeira.
            var campanhas = await db.Campanhas
                .Where(c => c.Id == evento.CampanhaId)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(c => c.ValorTotalArrecadado, c => c.ValorTotalArrecadado + evento.Valor),
                    cancellationToken);

            if (campanhas == 0)
                throw new CampanhaNaoEncontradaException(evento.CampanhaId);

            var processadaAntes = await db.Doacoes
                .Where(d => d.Id == evento.DoacaoId)
                .Select(d => (DateTimeOffset?)d.ProcessadaEm)
                .SingleOrDefaultAsync(cancellationToken);

            if (processadaAntes is not null)
            {
                await transacao.RollbackAsync(cancellationToken);
                return new RegistroDoacao(false, processadaAntes.Value);
            }

            db.Doacoes.Add(new Doacao
            {
                Id = evento.DoacaoId,
                CampanhaId = evento.CampanhaId,
                DoadorId = evento.DoadorId,
                Valor = evento.Valor,
                RecebidaEm = evento.RecebidaEm,
                ProcessadaEm = processadaEm
            });

            await db.SaveChangesAsync(cancellationToken);
            await transacao.CommitAsync(cancellationToken);
            return new RegistroDoacao(true, processadaEm);
        });
}
