using DairyControl.Application.DTOs;
using DairyControl.Application.Queries;
using DairyControl.Application.Seguridad;
using DairyControl.Application.Services;
using DairyControl.Domain.Entities;
using DairyControl.Domain.Enums;
using DairyControl.Domain.Exceptions;
using DairyControl.Domain.Interfaces;
using Moq;

namespace DairyControl.Application.Tests
{
    public class InsumoAppServiceTests
    {
        private static readonly TimeProvider Reloj = new RelojFijo(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
        private static readonly byte[] VersionLeida = [1, 2, 3, 4, 5, 6, 7, 8];
        private static readonly string VersionTexto = Convert.ToBase64String(VersionLeida);

        private sealed class Escenario
        {
            public Mock<IInsumoRepository> Insumos { get; } = new();
            public Mock<IInsumoQueries> Queries { get; } = new();
            public Mock<IHistorialQueries> Historial { get; } = new();
            public Mock<IUsuarioActual> Actual { get; } = new();
            public Guid AdminId { get; } = Guid.NewGuid();
            public Insumo Insumo { get; } = Insumo.Crear("Cuajo líquido", UnidadMedida.Litro, Guid.NewGuid());

            public Escenario()
            {
                Actual.Setup(a => a.Id).Returns(AdminId);
                Insumos.Setup(i => i.GetLeidoAsync(Insumo.Id)).ReturnsAsync(new InsumoLeido(Insumo, VersionLeida));
                Queries.Setup(q => q.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Guid id) => new InsumoDto { Id = id, Nombre = "leído", Unidad = "Litro" });
            }

            public InsumoAppService Servicio() => new(Insumos.Object, Queries.Object, Historial.Object, Actual.Object, Reloj);

            public void VerificarNadaGuardado()
            {
                Insumos.Verify(i => i.AddAsync(It.IsAny<Insumo>()), Times.Never);
                Insumos.Verify(i => i.UpdateAsync(It.IsAny<Insumo>(), It.IsAny<byte[]?>(), It.IsAny<CambioRegistrado>()), Times.Never);
            }
        }

        private static RenombrarInsumoDto Renombrar(string? nombre = "Cuajo líquido bovino", string? motivo = "El nombre estaba mal escrito", string? version = null) =>
            new() { Nombre = nombre, Motivo = motivo, Version = version ?? VersionTexto };

        [Theory]
        [InlineData("Litro", UnidadMedida.Litro)]
        [InlineData("kilogramo", UnidadMedida.Kilogramo)]
        [InlineData("SOBRE", UnidadMedida.Sobre)]
        public async Task CrearAsync_ValidData_SavesTheInsumoCreditedToTheCurrentUser(string unidad, UnidadMedida esperada)
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var resultado = await escenario.Servicio().CrearAsync(new CrearInsumoDto { Nombre = "  Sal fina  ", Unidad = unidad });

            // Assert
            Assert.NotNull(resultado);
            escenario.Insumos.Verify(i => i.AddAsync(It.Is<Insumo>(x => x.Nombre == "Sal fina" && x.Unidad == esperada
                && x.CreadoPorUsuarioId == escenario.AdminId && x.Activo)), Times.Once);
            escenario.Queries.Verify(q => q.GetByIdAsync(resultado.Id), Times.Once);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Bolsa")]
        [InlineData("2")]
        public async Task CrearAsync_UnknownUnit_Throws400OnUnidadAndSavesNothing(string? unidad)
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() => escenario.Servicio().CrearAsync(new CrearInsumoDto { Nombre = "Sal", Unidad = unidad }));

            // Assert
            Assert.Equal("unidad", ex.Campo);
            escenario.VerificarNadaGuardado();
        }

        [Fact]
        public async Task CrearAsync_BlankName_Throws400OnNombreAndSavesNothing()
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() => escenario.Servicio().CrearAsync(new CrearInsumoDto { Nombre = "  ", Unidad = "Litro" }));

            // Assert
            Assert.Equal("nombre", ex.Campo);
            escenario.VerificarNadaGuardado();
        }

        [Fact]
        public async Task CrearAsync_NameTaken_Throws409AndSavesNothing()
        {
            // Arrange
            var escenario = new Escenario();
            escenario.Insumos.Setup(i => i.ExisteNombreAsync("Sal fina", null)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<ConflictoDeUnicidadException>(() => escenario.Servicio().CrearAsync(new CrearInsumoDto { Nombre = " Sal fina ", Unidad = "Kilogramo" }));
            escenario.VerificarNadaGuardado();
        }

        [Fact]
        public async Task RenombrarAsync_ValidName_SavesWithTheVersionAndTheHistoryEntry()
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var resultado = await escenario.Servicio().RenombrarAsync(escenario.Insumo.Id, Renombrar());

            // Assert
            Assert.NotNull(resultado);
            escenario.Insumos.Verify(i => i.UpdateAsync(escenario.Insumo, It.Is<byte[]?>(v => v != null && v.SequenceEqual(VersionLeida)),
                It.Is<CambioRegistrado>(c => c.Entidad == CambioRegistrado.EntidadInsumo && c.Campo == "nombre" && c.ValorAnterior == "Cuajo líquido"
                    && c.ValorNuevo == "Cuajo líquido bovino" && c.UsuarioId == escenario.AdminId)), Times.Once);
        }

        [Fact]
        public async Task RenombrarAsync_InsumoDoesNotExist_ReturnsNullAndSavesNothing()
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var resultado = await escenario.Servicio().RenombrarAsync(Guid.NewGuid(), Renombrar());

            // Assert
            Assert.Null(resultado);
            escenario.VerificarNadaGuardado();
        }

        [Fact]
        public async Task RenombrarAsync_NameOfAnotherInsumo_Throws409AndSavesNothing()
        {
            // Arrange
            var escenario = new Escenario();
            escenario.Insumos.Setup(i => i.ExisteNombreAsync("Cuajo líquido bovino", escenario.Insumo.Id)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<ConflictoDeUnicidadException>(() => escenario.Servicio().RenombrarAsync(escenario.Insumo.Id, Renombrar()));
            escenario.VerificarNadaGuardado();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("cort")]
        public async Task RenombrarAsync_MissingOrShortReason_Throws400OnMotivo(string? motivo)
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() => escenario.Servicio().RenombrarAsync(escenario.Insumo.Id, Renombrar(motivo: motivo)));

            // Assert
            Assert.Equal("motivo", ex.Campo);
            escenario.VerificarNadaGuardado();
        }

        [Fact]
        public async Task RenombrarAsync_WithoutVersion_Throws400OnVersion()
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var ex = await Assert.ThrowsAsync<ReglaDeNegocioException>(() => escenario.Servicio().RenombrarAsync(escenario.Insumo.Id, Renombrar(version: " ")));

            // Assert
            Assert.Equal("version", ex.Campo);
            escenario.VerificarNadaGuardado();
        }

        [Fact]
        public async Task DesactivarAsync_ActiveInsumo_SavesTheChangeAndTheHistoryEntry()
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var resultado = await escenario.Servicio().DesactivarAsync(escenario.Insumo.Id, new MotivoCambioDto { Motivo = "Ya no se compra" });

            // Assert
            Assert.True(resultado);
            Assert.False(escenario.Insumo.Activo);
            escenario.Insumos.Verify(i => i.UpdateAsync(escenario.Insumo, null,
                It.Is<CambioRegistrado>(c => c.Campo == "activo" && c.ValorNuevo == "Inactivo" && c.Motivo == "Ya no se compra")), Times.Once);
        }

        [Fact]
        public async Task DesactivarAsync_InsumoDoesNotExist_ReturnsFalse()
        {
            // Arrange
            var escenario = new Escenario();

            // Act
            var resultado = await escenario.Servicio().DesactivarAsync(Guid.NewGuid(), new MotivoCambioDto { Motivo = "Ya no se compra" });

            // Assert
            Assert.False(resultado);
            escenario.VerificarNadaGuardado();
        }

        [Fact]
        public async Task ReactivarAsync_InactiveInsumo_SavesTheChange()
        {
            // Arrange
            var escenario = new Escenario();
            escenario.Insumo.Desactivar(Domain.ValueObjects.MotivoDeCambio.Create("Ya no se compra"), escenario.AdminId, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

            // Act
            var resultado = await escenario.Servicio().ReactivarAsync(escenario.Insumo.Id, new MotivoCambioDto { Motivo = "Se volvió a comprar" });

            // Assert
            Assert.True(resultado);
            Assert.True(escenario.Insumo.Activo);
            escenario.Insumos.Verify(i => i.UpdateAsync(escenario.Insumo, null, It.Is<CambioRegistrado>(c => c.ValorNuevo == "Activo")), Times.Once);
        }

        [Fact]
        public async Task GetHistorialAsync_AsksForTheHistoryOfTheInsumo()
        {
            // Arrange
            var escenario = new Escenario();
            escenario.Historial.Setup(h => h.GetAsync(CambioRegistrado.EntidadInsumo, escenario.Insumo.Id)).ReturnsAsync([]);

            // Act
            var resultado = await escenario.Servicio().GetHistorialAsync(escenario.Insumo.Id);

            // Assert
            Assert.NotNull(resultado);
            escenario.Historial.Verify(h => h.GetAsync(CambioRegistrado.EntidadInsumo, escenario.Insumo.Id), Times.Once);
        }
    }
}
