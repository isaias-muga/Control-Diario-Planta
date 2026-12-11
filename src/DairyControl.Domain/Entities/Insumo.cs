using DairyControl.Domain.Enums;
using DairyControl.Domain.Exceptions;
using DairyControl.Domain.ValueObjects;

namespace DairyControl.Domain.Entities
{
    /// <summary>
    /// An item of the catalog of insumos (rennet, calcium chloride, cultures, salt, packaging...): its name and the unit it is counted in.
    /// The name is unique in the catalog. Insumos are never deleted: they are deactivated (not offered for new purchases, all history kept).
    /// The unit cannot change once created.
    /// </summary>
    public class Insumo
    {
        public const int NombreMaxLength = 200;

        public Guid Id { get; private set; }
        public string Nombre { get; private set; } = null!;
        public UnidadMedida Unidad { get; private set; }

        /// <summary>An inactive insumo is not offered for new purchases but keeps its stock and history.</summary>
        public bool Activo { get; private set; } = true;

        /// <summary>Who created it (another aggregate, by id).</summary>
        public Guid CreadoPorUsuarioId { get; private set; }

        public static Insumo Crear(string nombre, UnidadMedida unidad, Guid creadoPorUsuarioId)
        {
            if (creadoPorUsuarioId == Guid.Empty)
            {
                throw new ReglaDeNegocioException("El usuario que crea el insumo es obligatorio.", nameof(creadoPorUsuarioId));
            }
            if (!Enum.IsDefined(unidad))
            {
                throw new ReglaDeNegocioException("La unidad no es válida.", nameof(unidad));
            }

            return new Insumo
            {
                Id = Guid.NewGuid(),
                Nombre = NormalizarNombre(nombre),
                Unidad = unidad,
                CreadoPorUsuarioId = creadoPorUsuarioId
            };
        }

        /// <summary>Corrects the name (with a reason) and returns the history entry. The old name stays in the history.</summary>
        public CambioRegistrado Renombrar(string nombre, MotivoDeCambio motivo, Guid usuarioId, DateTime enUtc)
        {
            ArgumentNullException.ThrowIfNull(motivo);
            var nuevo = NormalizarNombre(nombre);
            if (nuevo == Nombre)
            {
                throw new ReglaDeNegocioException("El nombre no cambió.", nameof(nombre));
            }
            var cambio = CambioRegistrado.Crear(CambioRegistrado.EntidadInsumo, Id, Guid.NewGuid(), CambioRegistrado.Campos.Nombre, Nombre, nuevo, usuarioId, enUtc, motivo);
            Nombre = nuevo;
            return cambio;
        }

        public CambioRegistrado Desactivar(MotivoDeCambio motivo, Guid usuarioId, DateTime enUtc)
        {
            ArgumentNullException.ThrowIfNull(motivo);
            if (!Activo)
            {
                throw new ReglaDeNegocioException("El insumo ya está desactivado.", "id");
            }
            var cambio = CambioRegistrado.Crear(CambioRegistrado.EntidadInsumo, Id, Guid.NewGuid(), CambioRegistrado.Campos.Activo, "Activo", "Inactivo", usuarioId, enUtc, motivo);
            Activo = false;
            return cambio;
        }

        public CambioRegistrado Reactivar(MotivoDeCambio motivo, Guid usuarioId, DateTime enUtc)
        {
            ArgumentNullException.ThrowIfNull(motivo);
            if (Activo)
            {
                throw new ReglaDeNegocioException("El insumo ya está activo.", "id");
            }
            var cambio = CambioRegistrado.Crear(CambioRegistrado.EntidadInsumo, Id, Guid.NewGuid(), CambioRegistrado.Campos.Activo, "Inactivo", "Activo", usuarioId, enUtc, motivo);
            Activo = true;
            return cambio;
        }

        private static string NormalizarNombre(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
            {
                throw new ReglaDeNegocioException("El nombre del insumo no puede estar vacío.", nameof(nombre));
            }

            var nombreTrim = nombre.Trim();
            if (nombreTrim.Length > NombreMaxLength)
            {
                throw new ReglaDeNegocioException($"El nombre del insumo no puede exceder {NombreMaxLength} caracteres.", nameof(nombre));
            }
            return nombreTrim;
        }

        private Insumo() { }
    }
}
