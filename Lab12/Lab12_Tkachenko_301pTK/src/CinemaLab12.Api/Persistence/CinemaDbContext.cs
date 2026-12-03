using Microsoft.EntityFrameworkCore;

namespace CinemaLab12.Api.Persistence;

public sealed class CinemaDbContext(
    DbContextOptions<CinemaDbContext> options) : DbContext(options)
{
    public DbSet<ScreeningRow> Screenings => Set<ScreeningRow>();
    public DbSet<TicketRow> Tickets => Set<TicketRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ScreeningRow>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.MovieTitle).IsRequired().HasMaxLength(200);
            entity.Property(s => s.HallName).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Status).IsRequired().HasMaxLength(32);

            // Зв'язок один-до-багатьох (One-to-Many): 1 ScreeningRow -> N TicketRow
            entity.HasMany(s => s.Tickets)
                .WithOne(t => t.Screening)
                .HasForeignKey(t => t.ScreeningRowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TicketRow>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.CustomerName).IsRequired().HasMaxLength(150);
            entity.Property(t => t.Tariff).IsRequired().HasMaxLength(50);

            // Унікальний індекс для захисту від подвійного бронювання одного місця на рівні БД
            entity.HasIndex(t => new { t.ScreeningRowId, t.Row, t.Number })
                .IsUnique();
        });
    }
}
