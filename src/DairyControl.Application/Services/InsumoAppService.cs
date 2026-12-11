using DairyControl.Application.DTOs;
using DairyControl.Application.Queries;
using DairyControl.Application.Seguridad;
using DairyControl.Domain.Entities;
using DairyControl.Domain.Enums;
using DairyControl.Domain.Exceptions;
using DairyControl.Domain.Interfaces;
using DairyControl.Domain.ValueObjects;

namespace DairyControl.Application.Services
{
    /// <summary>
    /// The catalog of insumos. Everyone who reads sees it; creating, renaming, deactivating and reactivating are Admin only (the controller
    /// names the policy). Each change but the creation needs a reason and writes a history entry; insumos are never deleted.
    /// </summary>
    public class InsumoAppService
    {
        private const string MensajeNombreDuplicado = "Ya existe un insumo con ese nombre.";

        private readonly IInsumoRepository _insumos;
        private readonly IInsumoQueries _queries;
        private readonly IHistorialQueries _historial;
        private readonly IUsuarioActual _actual;
        private readonly TimeProvider _reloj;

        public InsumoAppService(IInsumoRepository insumos, IInsumoQueries queries, IHistorialQueries historial, IUsuarioActual actual, TimeProvider reloj)
        {
            _insumos = insumos;
            _queries = queries;
            _historial = historial;
            _actual = actual;
            _reloj = reloj;
        }

        public Task<IReadOnlyList<InsumoDto>> GetAllAsync() => _queries.GetAllAsync();

        public Task<InsumoDto?> GetByIdAsync(Guid id) => _queries.GetByIdAsync(id);

        public async Task<InsumoDto> CrearAsync(CrearInsumoDto dto)
        {
            var unidad = ParsearUnidad(dto.Unidad);
            var insumo = Insumo.Crear(dto.Nombre ?? string.Empty, unidad, UsuarioActualId());
            if (await _insumos.ExisteNombreAsync(insumo.Nombre))
            {
                throw new ConflictoDeUnicidadException(MensajeNombreDuplicado);
            }

            await _insumos.AddAsync(insumo);
            return await _queries.GetByIdAsync(insumo.Id)
                ?? throw new InvalidOperationException("El insumo recién creado no se encontró.");
        }

        public async Task<InsumoDto?> RenombrarAsync(Guid id, RenombrarInsumoDto dto)
        {
            var motivo = MotivoDeCambio.Create(dto.Motivo);
            var versionLeida = RecepcionAppService.LeerVersion(dto.Version);
            var usuarioId = UsuarioActualId();

            var leido = await _insumos.GetLeidoAsync(id);
            if (leido is null)
                return null;

            var cambio = leido.Insumo.Renombrar(dto.Nombre ?? string.Empty, motivo, usuarioId, _reloj.GetUtcNow().UtcDateTime);
            if (await _insumos.ExisteNombreAsync(leido.Insumo.Nombre, exceptoId: id))
            {
                throw new ConflictoDeUnicidadException(MensajeNombreDuplicado);
            }
            await _insumos.UpdateAsync(leido.Insumo, versionLeida, cambio);
            return await _queries.GetByIdAsync(id);
        }

        /// <summary>Returns false when the insumo does not exist.</summary>
        public async Task<bool> DesactivarAsync(Guid id, MotivoCambioDto dto)
        {
            var motivo = MotivoDeCambio.Create(dto.Motivo);
            var usuarioId = UsuarioActualId();

            var leido = await _insumos.GetLeidoAsync(id);
            if (leido is null)
                return false;

            var cambio = leido.Insumo.Desactivar(motivo, usuarioId, _reloj.GetUtcNow().UtcDateTime);
            await _insumos.UpdateAsync(leido.Insumo, null, cambio);
            return true;
        }

        /// <summary>Returns false when the insumo does not exist.</summary>
        public async Task<bool> ReactivarAsync(Guid id, MotivoCambioDto dto)
        {
            var motivo = MotivoDeCambio.Create(dto.Motivo);
            var usuarioId = UsuarioActualId();

            var leido = await _insumos.GetLeidoAsync(id);
            if (leido is null)
                return false;

            var cambio = leido.Insumo.Reactivar(motivo, usuarioId, _reloj.GetUtcNow().UtcDateTime);
            await _insumos.UpdateAsync(leido.Insumo, null, cambio);
            return true;
        }

        public Task<IReadOnlyList<CorreccionDto>?> GetHistorialAsync(Guid id) =>
            _historial.GetAsync(CambioRegistrado.EntidadInsumo, id);

        private static UnidadMedida ParsearUnidad(string? texto)
        {
            // By name only: Enum.TryParse would also take "3" and map it to a unit by its number
            if (texto is null || !Enum.GetNames<UnidadMedida>().Contains(texto, StringComparer.OrdinalIgnoreCase)
                || !Enum.TryParse<UnidadMedida>(texto, ignoreCase: true, out var unidad))
            {
                throw new ReglaDeNegocioException("La unidad no es válida.", "unidad");
            }
            return unidad;
        }

        private Guid UsuarioActualId() =>
            _actual.Id ?? throw new InvalidOperationException("No hay un usuario autenticado en la solicitud.");
    }
}
