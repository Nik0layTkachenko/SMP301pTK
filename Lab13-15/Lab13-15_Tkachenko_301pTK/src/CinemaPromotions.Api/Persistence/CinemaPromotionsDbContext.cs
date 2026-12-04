using Microsoft.EntityFrameworkCore;

namespace CinemaPromotions.Api.Persistence;

public sealed class CinemaPromotionsDbContext(
    DbContextOptions<CinemaPromotionsDbContext> options) : DbContext(options)
{
    public DbSet<PromotionRow> Promotions => Set<PromotionRow>();
    public DbSet<PromotionUsageRow> PromotionUsages => Set<PromotionUsageRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PromotionRow>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Code).IsRequired().HasMaxLength(32);
            entity.Property(p => p.Status).IsRequired().HasMaxLength(24);

            // Унікальність коду промокоду
            entity.HasIndex(p => p.Code).IsUnique();

            // Зв'язок один-до-багатьох: 1 PromotionRow -> N PromotionUsageRow
            entity.HasMany(p => p.Usages)
                .WithOne(u => u.Promotion)
                .HasForeignKey(u => u.PromotionRowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PromotionUsageRow>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.CustomerName).IsRequired().HasMaxLength(150);
        });
    }
}
