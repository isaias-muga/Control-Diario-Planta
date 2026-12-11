using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DairyControl.Application.DTOs;
using DairyControl.Domain.Entities;
using DairyControl.Domain.Enums;
using DairyControl.Domain.Interfaces;
using Moq;

namespace DairyControl.Api.Tests
{
    // The HTTP answers of the catalog of insumos: who may call what is in the matrix (AutorizacionTests); here, what each answer looks like.
    public class InsumosControllerTests : IClassFixture<FabricaDeApi>
    {
        private readonly FabricaDeApi _fabrica;

        public InsumosControllerTests(FabricaDeApi fabrica)
        {
            _fabrica = fabrica;
        }

        [Fact]
        public async Task Crear_ValidInsumo_Returns201WithTheLocationOfTheInsumo()
        {
            // Arrange
            _fabrica.Insumos.Reset();
            _fabrica.InsumoQueries.Setup(q => q.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync((Guid id) => new InsumoDto { Id = id, Nombre = "Sal fina", Unidad = "Kilogramo", Activo = true, Version = "AQIDBAUGBwg=" });
            var cliente = _fabrica.ClienteDe(RolUsuario.Admin);

            // Act
            var respuesta = await cliente.PostAsJsonAsync("/api/Insumos", new { nombre = "Sal fina", unidad = "Kilogramo" }, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var creado = await respuesta.Content.ReadFromJsonAsync<InsumoDto>(TestContext.Current.CancellationToken);
            Assert.NotNull(creado);
            Assert.EndsWith($"/api/Insumos/{creado.Id}", respuesta.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
            _fabrica.Insumos.Verify(i => i.AddAsync(It.Is<Insumo>(x => x.Nombre == "Sal fina" && x.Unidad == UnidadMedida.Kilogramo)), Times.Once);
        }

        [Fact]
        public async Task Crear_UnknownUnit_Returns400OnUnidad()
        {
            // Arrange
            _fabrica.Insumos.Reset();
            var cliente = _fabrica.ClienteDe(RolUsuario.Admin);

            // Act
            var respuesta = await cliente.PostAsJsonAsync("/api/Insumos", new { nombre = "Sal fina", unidad = "Bolsa" }, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
            Assert.Equal("unidad", cuerpo.GetProperty("field").GetString());
            _fabrica.Insumos.Verify(i => i.AddAsync(It.IsAny<Insumo>()), Times.Never);
        }

        [Fact]
        public async Task Crear_NameTaken_Returns409WithAMessage()
        {
            // Arrange
            _fabrica.Insumos.Reset();
            _fabrica.Insumos.Setup(i => i.ExisteNombreAsync("Sal fina", null)).ReturnsAsync(true);
            var cliente = _fabrica.ClienteDe(RolUsuario.Admin);

            // Act
            var respuesta = await cliente.PostAsJsonAsync("/api/Insumos", new { nombre = "Sal fina", unidad = "Kilogramo" }, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
            Assert.Equal("Ya existe un insumo con ese nombre.", cuerpo.GetProperty("error").GetString());
            _fabrica.Insumos.Verify(i => i.AddAsync(It.IsAny<Insumo>()), Times.Never);
        }

        [Fact]
        public async Task Desactivar_UnknownInsumo_Returns404()
        {
            // Arrange
            _fabrica.Insumos.Reset();
            var cliente = _fabrica.ClienteDe(RolUsuario.Admin);

            // Act
            var respuesta = await cliente.PostAsJsonAsync($"/api/Insumos/{Guid.NewGuid()}/desactivar", new { motivo = "Ya no se compra" }, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }
    }
}
