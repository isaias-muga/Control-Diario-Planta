namespace DairyControl.Domain.Enums;

/// <summary>
/// The unit an insumo is counted in. It is fixed when the insumo is created (stock and movements are in this unit).
/// Stored by name, so a unit can be added later without touching the existing rows.
/// </summary>
public enum UnidadMedida
{
    Kilogramo,
    Gramo,
    Litro,
    Mililitro,
    Unidad,
    Sobre
}
