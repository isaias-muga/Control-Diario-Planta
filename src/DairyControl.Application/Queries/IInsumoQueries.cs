using DairyControl.Application.DTOs;

namespace DairyControl.Application.Queries
{
    // Read side of the catalog of insumos (with the row version, which only the database knows), sorted by name.
    public interface IInsumoQueries
    {
        Task<IReadOnlyList<InsumoDto>> GetAllAsync();

        Task<InsumoDto?> GetByIdAsync(Guid id);
    }
}
