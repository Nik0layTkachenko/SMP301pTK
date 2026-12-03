using CinemaLab12.Api.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CinemaLab12.Tests;

// Перевірка збереження один-до-багатьох (ScreeningRow -> TicketRow) та запитів AsNoTracking/Include у SQLite
public class CinemaDbContextTests
{
    private static async Task<(SqliteConnection Connection, DbContextOptions<CinemaDbContext> Options)> CreateSqliteInMemoryAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<CinemaDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var setupContext = new CinemaDbContext(options);
        await setupContext.Database.MigrateAsync();

        return (connection, options);
    }

    [Fact]
    public async Task SaveAndLoadScreeningWithMultipleTickets_PreservesOneToManyRelationship()
    {
        var (connection, options) = await CreateSqliteInMemoryAsync();
        await using var _ = connection;

        Guid screeningId = Guid.NewGuid();

        await using (var writeContext = new CinemaDbContext(options))
        {
            var screening = new ScreeningRow
            {
                Id = screeningId,
                MovieTitle = "Дюна: Частина друга",
                HallName = "Зал IMAX",
                RowsCount = 5,
                SeatsPerRow = 10,
                StartTime = new DateTime(2026, 12, 20, 19, 0, 0),
                BasePrice = 220m,
                Status = "Scheduled",
                Tickets =
                [
                    new TicketRow
                    {
                        Id = Guid.NewGuid(),
                        ScreeningRowId = screeningId,
                        CustomerName = "Олександр Коваль",
                        Row = 2,
                        Number = 4,
                        Tariff = "Regular",
                        FinalPrice = 220m,
                        PurchasedAt = DateTime.UtcNow
                    },
                    new TicketRow
                    {
                        Id = Guid.NewGuid(),
                        ScreeningRowId = screeningId,
                        CustomerName = "Марія Бондар",
                        Row = 2,
                        Number = 5,
                        Tariff = "Student",
                        FinalPrice = 176m,
                        PurchasedAt = DateTime.UtcNow
                    }
                ]
            };

            writeContext.Screenings.Add(screening);
            await writeContext.SaveChangesAsync();
        }

        // Читання новим контекстом (імітація повторного запуску) з AsNoTracking та Include
        await using (var readContext = new CinemaDbContext(options))
        {
            ScreeningRow? restored = await readContext.Screenings
                .AsNoTracking()
                .Include(s => s.Tickets)
                .FirstOrDefaultAsync(s => s.Id == screeningId);

            Assert.NotNull(restored);
            Assert.Equal("Дюна: Частина друга", restored.MovieTitle);
            Assert.Equal(2, restored.Tickets.Count);
            Assert.Contains(restored.Tickets, t => t.Row == 2 && t.Number == 4);
            Assert.Contains(restored.Tickets, t => t.Row == 2 && t.Number == 5);
        }
    }

    [Fact]
    public async Task FilterByStatusWithLinqToEntities_ReturnsMatchingScreeningsOnly()
    {
        var (connection, options) = await CreateSqliteInMemoryAsync();
        await using var _ = connection;

        await using (var writeContext = new CinemaDbContext(options))
        {
            writeContext.Screenings.AddRange(
                new ScreeningRow
                {
                    Id = Guid.NewGuid(),
                    MovieTitle = "Оппенгеймер",
                    HallName = "Зал 1",
                    RowsCount = 4,
                    SeatsPerRow = 8,
                    StartTime = new DateTime(2026, 12, 21, 18, 0, 0),
                    BasePrice = 200m,
                    Status = "Scheduled"
                },
                new ScreeningRow
                {
                    Id = Guid.NewGuid(),
                    MovieTitle = "Інтерстеллар",
                    HallName = "Зал 2",
                    RowsCount = 4,
                    SeatsPerRow = 8,
                    StartTime = new DateTime(2026, 12, 21, 15, 0, 0),
                    BasePrice = 180m,
                    Status = "Finished"
                });

            await writeContext.SaveChangesAsync();
        }

        await using (var readContext = new CinemaDbContext(options))
        {
            List<ScreeningRow> scheduled = await readContext.Screenings
                .AsNoTracking()
                .Where(s => s.Status == "Scheduled")
                .ToListAsync();

            var onlyItem = Assert.Single(scheduled);
            Assert.Equal("Оппенгеймер", onlyItem.MovieTitle);
        }
    }
}
