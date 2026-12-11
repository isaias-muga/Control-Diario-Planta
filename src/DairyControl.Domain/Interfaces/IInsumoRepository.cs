using DairyControl.Domain.Entities;

namespace DairyControl.Domain.Interfaces
{
    public interface IInsumoRepository
    {
        /// <summary>Whether another insumo already has this name (trimmed; compared as the database collation does).</summary>
        Task<bool> ExisteNombreAsync(string nombre, Guid? exceptoId = null);

        /// <summary>Throws <see cref="Exceptions.ConflictoDeUnicidadException"/> when the name is taken.</summary>
        Task AddAsync(Insumo insumo);

        /// <summary>The insumo (tracked, so a change can be saved) with the version it had when it was read.</summary>
        Task<InsumoLeido?> GetLeidoAsync(Guid id);

        /// <summary>
        /// Saves the changes of the insumo and the history entry that describes them in one go. If <paramref name="versionLeida"/> is given and
        /// the stored version is different, it throws <see cref="Exceptions.ConflictoDeConcurrenciaException"/>; a name that is taken throws
        /// <see cref="Exceptions.ConflictoDeUnicidadException"/>.
        /// </summary>
        Task UpdateAsync(Insumo insumo, byte[]? versionLeida, CambioRegistrado cambio);
    }

    /// <summary>An insumo and its concurrency version, which is kept out of the entity.</summary>
    public sealed class InsumoLeido
    {
        public InsumoLeido(Insumo insumo, byte[] version)
        {
            Insumo = insumo;
            Version = version;
        }

        public Insumo Insumo { get; }
        public byte[] Version { get; }
    }
}
