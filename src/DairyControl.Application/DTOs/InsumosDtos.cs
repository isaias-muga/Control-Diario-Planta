namespace DairyControl.Application.DTOs
{
    /// <summary>An item of the catalog of insumos.</summary>
    public class InsumoDto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = null!;

        /// <summary>The name of the unit (UnidadMedida): Kilogramo, Gramo, Litro, Mililitro, Unidad or Sobre.</summary>
        public string Unidad { get; set; } = null!;

        /// <summary>An inactive insumo is not offered for new purchases but keeps its stock and history.</summary>
        public bool Activo { get; set; } = true;

        /// <summary>The row version (base64): a rename must send it back, so a stale edit is refused.</summary>
        public string? Version { get; set; }
    }

    public class CrearInsumoDto
    {
        public string? Nombre { get; set; }
        public string? Unidad { get; set; }
    }

    public class RenombrarInsumoDto
    {
        public string? Nombre { get; set; }
        public string? Motivo { get; set; }
        public string? Version { get; set; }
    }
}
