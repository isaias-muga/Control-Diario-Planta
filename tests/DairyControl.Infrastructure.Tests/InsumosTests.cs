using DairyControl.Domain.Entities;
using DairyControl.Domain.Enums;
using DairyControl.Domain.Exceptions;
using DairyControl.Domain.ValueObjects;
using DairyControl.Infrastructure.Persistence;
using DairyControl.Infrastructure.Persistence.Queries;
using DairyControl.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DairyControl.Infrastructure.Tests
{
    // The catalog of insumos against the real repository and queries on in-memory SQLite. SQLite does not cover the SQL Server rowversion
    // (a trigger stands in for it) nor its unique-violation error numbers (see UnicidadSqlTests): here the unique index is proven to exist.
    public class InsumosTests : IDisposable
    {
        private static readonly DateTime AhoraUtc = new(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc);
        private static readonly MotivoDeCambio Motivo = MotivoDeCambio.Create("El nombre estaba mal escrito");

        private readonly SqliteConnection _connection;
        private readonly Guid _adminId;

        public InsumosTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();
            using var context = NuevoContexto();
            context.Database.EnsureCreated();
            UsuariosDePrueba.InstalarVersionDeFila(context);
            context.Database.ExecuteSqlRaw("CREATE TRIGGER Insumos_RowVersion_Insert AFTER INSERT ON Insumos BEGIN UPDATE Insumos SET RowVersion = randomblob(8) WHERE Id = NEW.Id; END;");
            context.Database.ExecuteSqlRaw("CREATE TRIGGER Insumos_RowVersion_Update AFTER UPDATE OF Nombre, Unidad, Activo ON Insumos BEGIN UPDATE Insumos SET RowVersion = randomblob(8) WHERE Id = NEW.Id; END;");
            _adminId = UsuariosDePrueba.CrearAdmin(context);
        }

        public void Dispose() => _connection.Dispose();

        private AppDbContext NuevoContexto() =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

        private async Task<Insumo> Agregar(string nombre, UnidadMedida unidad = UnidadMedida.Litro)
        {
            using var context = NuevoContexto();
            var insumo = Insumo.Crear(nombre, unidad, _adminId);
            await new InsumoRepository(context).AddAsync(insumo);
            return insumo;
        }

        [Fact]
        public async Task GetAllAsync_SeveralInsumos_ReturnsThemByNameWithUnitStateAndVersion()
        {
            // Arrange
            await Agregar("Sal fina", UnidadMedida.Kilogramo);
            await Agregar("Cuajo líquido", UnidadMedida.Litro);
            using var context = NuevoContexto();

            // Act
            var insumos = await new InsumoQueries(context).GetAllAsync();

            // Assert
            Assert.Equal(["Cuajo líquido", "Sal fina"], insumos.Select(i => i.Nombre));
            Assert.Equal(["Litro", "Kilogramo"], insumos.Select(i => i.Unidad));
            Assert.All(insumos, i => Assert.True(i.Activo));
            Assert.All(insumos, i => Assert.False(string.IsNullOrEmpty(i.Version)));
        }

        [Fact]
        public async Task AddAsync_TheUnit_IsStoredByName()
        {
            // Arrange
            var insumo = await Agregar("Fermento láctico", UnidadMedida.Sobre);
            using var context = NuevoContexto();

            // Act
            var texto = context.Database.SqlQueryRaw<string>("SELECT Unidad AS Value FROM Insumos WHERE Nombre = 'Fermento láctico'").Single();

            // Assert
            Assert.Equal("Sobre", texto);
            Assert.NotEqual(Guid.Empty, insumo.Id);
        }

        [Fact]
        public async Task AddAsync_SameNameTwice_IsRefusedByTheUniqueIndex()
        {
            // Arrange
            await Agregar("Sal fina");
            using var context = NuevoContexto();

            // Act & Assert: SQLite raises its own error (SQL Server's numbers become a 409, see UnicidadSqlTests); the index is there
            await Assert.ThrowsAsync<DbUpdateException>(() => new InsumoRepository(context).AddAsync(Insumo.Crear("Sal fina", UnidadMedida.Kilogramo, _adminId)));
        }

        [Fact]
        public async Task ExisteNombreAsync_OtherInsumoHasTheName_IsTrueButNotForItself()
        {
            // Arrange
            var sal = await Agregar("Sal fina");
            using var context = NuevoContexto();
            var repo = new InsumoRepository(context);

            // Act & Assert
            Assert.True(await repo.ExisteNombreAsync("  Sal fina "));
            Assert.False(await repo.ExisteNombreAsync("Sal fina", exceptoId: sal.Id));
            Assert.False(await repo.ExisteNombreAsync("Sal gruesa"));
        }

        [Fact]
        public async Task UpdateAsync_Rename_SavesTheNameAndTheHistoryEntryTogether()
        {
            // Arrange
            var insumo = await Agregar("Cuajo");
            using (var context = NuevoContexto())
            {
                var repo = new InsumoRepository(context);
                var leido = (await repo.GetLeidoAsync(insumo.Id))!;
                var cambio = leido.Insumo.Renombrar("Cuajo líquido", Motivo, _adminId, AhoraUtc);

                // Act
                await repo.UpdateAsync(leido.Insumo, leido.Version, cambio);
            }

            // Assert
            using var lectura = NuevoContexto();
            Assert.Equal("Cuajo líquido", (await new InsumoQueries(lectura).GetByIdAsync(insumo.Id))!.Nombre);
            var historial = await new HistorialQueries(lectura).GetAsync(CambioRegistrado.EntidadInsumo, insumo.Id);
            Assert.NotNull(historial);
            var correccion = Assert.Single(historial);
            Assert.Equal("El nombre estaba mal escrito", correccion.Motivo);
            var campo = Assert.Single(correccion.Cambios);
            Assert.Equal(("nombre", "Cuajo", "Cuajo líquido"), (campo.Campo, campo.ValorAnterior, campo.ValorNuevo));
        }

        [Fact]
        public async Task UpdateAsync_StaleVersion_ThrowsConflictAndSavesNothing()
        {
            // Arrange: two people read the insumo; the first one renames it
            var insumo = await Agregar("Cuajo");
            using var primero = NuevoContexto();
            using var segundo = NuevoContexto();
            var leidoPrimero = (await new InsumoRepository(primero).GetLeidoAsync(insumo.Id))!;
            var leidoSegundo = (await new InsumoRepository(segundo).GetLeidoAsync(insumo.Id))!;
            await new InsumoRepository(primero).UpdateAsync(leidoPrimero.Insumo, leidoPrimero.Version,
                leidoPrimero.Insumo.Renombrar("Cuajo líquido", Motivo, _adminId, AhoraUtc));

            // Act: the second one renames with the version it read
            var cambio = leidoSegundo.Insumo.Renombrar("Cuajo en polvo", Motivo, _adminId, AhoraUtc);
            await Assert.ThrowsAsync<ConflictoDeConcurrenciaException>(() => new InsumoRepository(segundo).UpdateAsync(leidoSegundo.Insumo, leidoSegundo.Version, cambio));

            // Assert
            using var lectura = NuevoContexto();
            Assert.Equal("Cuajo líquido", (await new InsumoQueries(lectura).GetByIdAsync(insumo.Id))!.Nombre);
            Assert.Equal(1, await lectura.HistorialCambios.CountAsync(c => c.EntidadId == insumo.Id, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task UpdateAsync_DeactivateAndReactivate_KeepsTheInsumoAndBothHistoryEntries()
        {
            // Arrange
            var insumo = await Agregar("Colorante");

            // Act: each change in its own request, as the API does
            using (var context = NuevoContexto())
            {
                var repo = new InsumoRepository(context);
                var leido = (await repo.GetLeidoAsync(insumo.Id))!;
                await repo.UpdateAsync(leido.Insumo, null, leido.Insumo.Desactivar(MotivoDeCambio.Create("Ya no se compra"), _adminId, AhoraUtc));
            }
            using (var context = NuevoContexto())
            {
                var repo = new InsumoRepository(context);
                var leido = (await repo.GetLeidoAsync(insumo.Id))!;
                await repo.UpdateAsync(leido.Insumo, null, leido.Insumo.Reactivar(MotivoDeCambio.Create("Se volvió a comprar"), _adminId, AhoraUtc.AddHours(1)));
            }

            // Assert
            using var lectura = NuevoContexto();
            Assert.True((await new InsumoQueries(lectura).GetByIdAsync(insumo.Id))!.Activo);
            var historial = await new HistorialQueries(lectura).GetAsync(CambioRegistrado.EntidadInsumo, insumo.Id);
            Assert.NotNull(historial);
            Assert.Equal(["Se volvió a comprar", "Ya no se compra"], historial.Select(c => c.Motivo));
        }

        [Fact]
        public async Task HistorialQueries_UnknownInsumo_ReturnsNull()
        {
            // Arrange
            using var context = NuevoContexto();

            // Act
            var historial = await new HistorialQueries(context).GetAsync(CambioRegistrado.EntidadInsumo, Guid.NewGuid());

            // Assert
            Assert.Null(historial);
        }

        [Fact]
        public void Model_InsumoCreatorForeignKey_IsRestrict()
        {
            // Arrange
            using var context = NuevoContexto();

            // Act
            var fk = context.Model.FindEntityType(typeof(Insumo))!.GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(Usuario));

            // Assert
            Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
        }
    }
}
