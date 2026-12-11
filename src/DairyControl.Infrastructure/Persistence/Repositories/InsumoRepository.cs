using DairyControl.Domain.Entities;
using DairyControl.Domain.Exceptions;
using DairyControl.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
namespace DairyControl.Infrastructure.Persistence.Repositories
{
    public class InsumoRepository : IInsumoRepository
    {
        // Shadow property (see InsumoConfiguration): the entity does not know about it
        private const string RowVersion = "RowVersion";
        private const string MensajeNombreDuplicado = "Ya existe un insumo con ese nombre.";

        private readonly AppDbContext _context;

        public InsumoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> ExisteNombreAsync(string nombre, Guid? exceptoId = null)
        {
            var buscado = nombre.Trim();
            return await _context.Insumos.AsNoTracking()
                .AnyAsync(i => i.Nombre == buscado && (exceptoId == null || i.Id != exceptoId));
        }

        // The unique index on Nombre is the last line of defense when two admins create the same insumo at once.
        public async Task AddAsync(Insumo insumo)
        {
            _context.Insumos.Add(insumo);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (UnicidadSql.EsViolacion(ex))
            {
                _context.Entry(insumo).State = EntityState.Detached;
                throw new ConflictoDeUnicidadException(MensajeNombreDuplicado);
            }
        }

        public async Task<InsumoLeido?> GetLeidoAsync(Guid id)
        {
            var insumo = await _context.Insumos.FirstOrDefaultAsync(i => i.Id == id);
            return insumo is null ? null : new InsumoLeido(insumo, VersionActual(insumo));
        }

        public async Task UpdateAsync(Insumo insumo, byte[]? versionLeida, CambioRegistrado cambio)
        {
            if (versionLeida != null)
            {
                // The UPDATE only matches the row if it still has the version the caller read
                _context.Entry(insumo).Property(RowVersion).OriginalValue = versionLeida;
            }
            // The history entry is saved in the same SaveChanges as the change it describes: both or none
            _context.HistorialCambios.Add(cambio);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.Entry(cambio).State = EntityState.Detached;
                throw new ConflictoDeConcurrenciaException();
            }
            catch (DbUpdateException ex) when (UnicidadSql.EsViolacion(ex))
            {
                _context.Entry(cambio).State = EntityState.Detached;
                throw new ConflictoDeUnicidadException(MensajeNombreDuplicado);
            }
        }

        private byte[] VersionActual(Insumo insumo) =>
            (byte[])_context.Entry(insumo).Property(RowVersion).CurrentValue!;
    }
}
