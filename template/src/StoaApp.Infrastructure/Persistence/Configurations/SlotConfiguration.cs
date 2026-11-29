#if (sample)
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoaApp.Domain.Aggregates.SlotAggregate;

namespace StoaApp.Infrastructure.Persistence.Configurations;

internal sealed class SlotConfiguration : IEntityTypeConfiguration<Slot>
{
    public void Configure(EntityTypeBuilder<Slot> builder)
    {
        builder.ToTable("slots");
        builder.HasKey(s => s.Id);
        // Ids are made in code (Guid v7), not by the database. Saying so lets EF treat a new reservation added to a
        // loaded slot as an insert, not as an update of a row that does not exist.
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Title).HasMaxLength(100);
        builder.ComplexProperty(s => s.When, when =>
        {
            when.Property(w => w.Start).HasColumnName("starts_at");
            when.Property(w => w.End).HasColumnName("ends_at");
        });
        builder.Ignore(s => s.SeatsLeft);

        // PostgreSQL's xmin system column: a free row version. Two bookings racing for the same slot
        // both update the row, so the second save fails instead of overbooking.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasMany(s => s.Reservations).WithOne().HasForeignKey(r => r.SlotId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Reservations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.CustomerId).HasMaxLength(64);
        builder.HasIndex(r => r.CustomerId);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
    }
}
#endif
