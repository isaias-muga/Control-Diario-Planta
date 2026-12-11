using DairyControl.Application.DTOs;
using DairyControl.Application.Queries;
using DairyControl.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DairyControl.Infrastructure.Persistence.Queries
{
    public class InsumoQueries : IInsumoQueries
    {
        private readonly AppDbContext _context;

        public InsumoQueries(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<InsumoDto>> GetAllAsync()
        {
            var filas = await Insumos().OrderBy(i => i.Nombre).ToListAsync();
            return filas.Select(ADto).ToList();
        }

        public async Task<InsumoDto?> GetByIdAsync(Guid id)
        {
            var fila = await Insumos().Where(i => i.Id == id).FirstOrDefaultAsync();
            return fila is null ? null : ADto(fila);
        }

        private IQueryable<FilaInsumo> Insumos() =>
            _context.Insumos
                .AsNoTracking()
                .Select(i => new FilaInsumo
                {
                    Id = i.Id,
                    Nombre = i.Nombre,
                    Unidad = i.Unidad,
                    Activo = i.Activo,
                    Version = EF.Property<byte[]>(i, "RowVersion")
                });

        private static InsumoDto ADto(FilaInsumo fila) => new()
        {
            Id = fila.Id,
            Nombre = fila.Nombre,
            Unidad = fila.Unidad.ToString(),
            Activo = fila.Activo,
            Version = fila.Version is null ? null : Convert.ToBase64String(fila.Version)
        };

        private sealed class FilaInsumo
        {
            public Guid Id { get; set; }
            public string Nombre { get; set; } = null!;
            public UnidadMedida Unidad { get; set; }
            public bool Activo { get; set; }
            public byte[]? Version { get; set; }
        }
    }
}
