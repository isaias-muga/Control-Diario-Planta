using DairyControl.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DairyControl.Infrastructure.Persistence.Configurations
{
    internal class InsumoConfiguration : IEntityTypeConfiguration<Insumo>
    {
        // Long enough for every UnidadMedida name, and for new ones
        private const int UnidadMaxLength = 20;

        public void Configure(EntityTypeBuilder<Insumo> builder)
        {
            builder.ToTable("Insumos");
            builder.HasKey(i => i.Id);
            builder.Property(i => i.Id).ValueGeneratedNever();
            builder.Property(i => i.Nombre)
                .IsRequired()
                .HasMaxLength(Insumo.NombreMaxLength);
            // The name is unique in the catalog: the last line of defense when two admins create the same insumo at once
            builder.HasIndex(i => i.Nombre).IsUnique();
            // Stored by name, so a new unit never renumbers the existing rows
            builder.Property(i => i.Unidad)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(UnidadMaxLength);
            builder.Property(i => i.Activo).IsRequired();
            // Concurrency token as a shadow property (the entity does not know about it): a stale rename is refused (409)
            builder.Property<byte[]>("RowVersion").IsRowVersion();
            // Who created it. A user is never deleted, so the FK restricts.
            builder.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(i => i.CreadoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
