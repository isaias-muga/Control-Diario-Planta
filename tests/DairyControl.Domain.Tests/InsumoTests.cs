using DairyControl.Domain.Entities;
using DairyControl.Domain.Enums;
using DairyControl.Domain.Exceptions;
using DairyControl.Domain.ValueObjects;

namespace DairyControl.Domain.Tests
{
    // The catalog of insumos: a name and a fixed unit. Rename, deactivate and reactivate need a reason and leave a history entry.
    public class InsumoTests
    {
        private static readonly Guid AdminId = Guid.NewGuid();
        private static readonly DateTime AhoraUtc = new(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc);
        private static readonly MotivoDeCambio Motivo = MotivoDeCambio.Create("El nombre estaba mal escrito");

        private static Insumo Nuevo() => Insumo.Crear("Cuajo líquido", UnidadMedida.Litro, AdminId);

        [Fact]
        public void Crear_ValidData_TrimsTheNameAndIsActive()
        {
            // Arrange & Act
            var insumo = Insumo.Crear("  Cloruro de calcio  ", UnidadMedida.Litro, AdminId);

            // Assert
            Assert.NotEqual(Guid.Empty, insumo.Id);
            Assert.Equal("Cloruro de calcio", insumo.Nombre);
            Assert.Equal(UnidadMedida.Litro, insumo.Unidad);
            Assert.True(insumo.Activo);
            Assert.Equal(AdminId, insumo.CreadoPorUsuarioId);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Crear_BlankName_ThrowsOnNombre(string? nombre)
        {
            // Act
            var ex = Assert.Throws<ReglaDeNegocioException>(() => Insumo.Crear(nombre!, UnidadMedida.Kilogramo, AdminId));

            // Assert
            Assert.Equal("nombre", ex.Campo);
        }

        [Fact]
        public void Crear_NameAtTheLimitAfterTrimming_IsAccepted()
        {
            // Arrange
            var nombre = "  " + new string('a', Insumo.NombreMaxLength) + "  ";

            // Act
            var insumo = Insumo.Crear(nombre, UnidadMedida.Unidad, AdminId);

            // Assert
            Assert.Equal(Insumo.NombreMaxLength, insumo.Nombre.Length);
        }

        [Fact]
        public void Crear_NameTooLong_ThrowsOnNombre()
        {
            // Act
            var ex = Assert.Throws<ReglaDeNegocioException>(() => Insumo.Crear(new string('a', Insumo.NombreMaxLength + 1), UnidadMedida.Unidad, AdminId));

            // Assert
            Assert.Equal("nombre", ex.Campo);
        }

        [Fact]
        public void Crear_UndefinedUnit_ThrowsOnUnidad()
        {
            // Act
            var ex = Assert.Throws<ReglaDeNegocioException>(() => Insumo.Crear("Sal", (UnidadMedida)99, AdminId));

            // Assert
            Assert.Equal("unidad", ex.Campo);
        }

        [Fact]
        public void Crear_WithoutUser_ThrowsOnTheUser()
        {
            // Act
            var ex = Assert.Throws<ReglaDeNegocioException>(() => Insumo.Crear("Sal", UnidadMedida.Kilogramo, Guid.Empty));

            // Assert
            Assert.Equal("creadoPorUsuarioId", ex.Campo);
        }

        [Fact]
        public void Renombrar_NewName_ChangesItAndRecordsOldAndNew()
        {
            // Arrange
            var insumo = Nuevo();

            // Act
            var cambio = insumo.Renombrar("  Cuajo líquido bovino  ", Motivo, AdminId, AhoraUtc);

            // Assert
            Assert.Equal("Cuajo líquido bovino", insumo.Nombre);
            Assert.Equal(CambioRegistrado.EntidadInsumo, cambio.Entidad);
            Assert.Equal(insumo.Id, cambio.EntidadId);
            Assert.Equal(CambioRegistrado.Campos.Nombre, cambio.Campo);
            Assert.Equal("Cuajo líquido", cambio.ValorAnterior);
            Assert.Equal("Cuajo líquido bovino", cambio.ValorNuevo);
            Assert.Equal("El nombre estaba mal escrito", cambio.Motivo);
            Assert.Equal(AdminId, cambio.UsuarioId);
            Assert.Equal(AhoraUtc, cambio.EnUtc);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Renombrar_BlankName_ThrowsAndKeepsTheName(string nombre)
        {
            // Arrange
            var insumo = Nuevo();

            // Act
            var ex = Assert.Throws<ReglaDeNegocioException>(() => insumo.Renombrar(nombre, Motivo, AdminId, AhoraUtc));

            // Assert
            Assert.Equal("nombre", ex.Campo);
            Assert.Equal("Cuajo líquido", insumo.Nombre);
        }

        [Fact]
        public void Renombrar_SameNameAfterTrimming_Throws()
        {
            // Arrange
            var insumo = Nuevo();

            // Act
            var ex = Assert.Throws<ReglaDeNegocioException>(() => insumo.Renombrar(" Cuajo líquido ", Motivo, AdminId, AhoraUtc));

            // Assert
            Assert.Equal("nombre", ex.Campo);
        }

        [Fact]
        public void Desactivar_ActiveInsumo_DeactivatesItAndRecordsTheChange()
        {
            // Arrange
            var insumo = Nuevo();

            // Act
            var cambio = insumo.Desactivar(Motivo, AdminId, AhoraUtc);

            // Assert
            Assert.False(insumo.Activo);
            Assert.Equal(CambioRegistrado.EntidadInsumo, cambio.Entidad);
            Assert.Equal(CambioRegistrado.Campos.Activo, cambio.Campo);
            Assert.Equal("Activo", cambio.ValorAnterior);
            Assert.Equal("Inactivo", cambio.ValorNuevo);
        }

        [Fact]
        public void Desactivar_AlreadyInactive_Throws()
        {
            // Arrange
            var insumo = Nuevo();
            insumo.Desactivar(Motivo, AdminId, AhoraUtc);

            // Act & Assert
            Assert.Throws<ReglaDeNegocioException>(() => insumo.Desactivar(Motivo, AdminId, AhoraUtc));
        }

        [Fact]
        public void Reactivar_InactiveInsumo_ReactivatesItAndRecordsTheChange()
        {
            // Arrange
            var insumo = Nuevo();
            insumo.Desactivar(Motivo, AdminId, AhoraUtc);

            // Act
            var cambio = insumo.Reactivar(Motivo, AdminId, AhoraUtc);

            // Assert
            Assert.True(insumo.Activo);
            Assert.Equal("Inactivo", cambio.ValorAnterior);
            Assert.Equal("Activo", cambio.ValorNuevo);
        }

        [Fact]
        public void Reactivar_AlreadyActive_Throws()
        {
            // Arrange
            var insumo = Nuevo();

            // Act & Assert
            Assert.Throws<ReglaDeNegocioException>(() => insumo.Reactivar(Motivo, AdminId, AhoraUtc));
        }
    }
}
