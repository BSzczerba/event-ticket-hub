using EventTicketHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventTicketHub.Infrastructure.Persistence.Configurations;

internal sealed class EventSeatConfiguration : IEntityTypeConfiguration<EventSeat>
{
    public void Configure(EntityTypeBuilder<EventSeat> builder)
    {
        builder.HasKey(es => es.Id);
        builder.Property(es => es.Price)
            .HasColumnType("numeric(10,2)")
            .IsRequired();
        builder.Property(es => es.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne<Event>()
            .WithMany()
            .HasForeignKey(es => es.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Seat>()
            .WithMany()
            .HasForeignKey(es => es.SeatId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(es => new { es.EventId, es.SeatId }).IsUnique();
        builder.HasIndex(es => es.Status);

        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();
    }
}
