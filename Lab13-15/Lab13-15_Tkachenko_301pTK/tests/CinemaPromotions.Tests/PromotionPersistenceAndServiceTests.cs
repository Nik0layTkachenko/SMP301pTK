using CinemaPromotions.Api.Application;
using CinemaPromotions.Api.Contracts;
using CinemaPromotions.Api.Persistence;
using CinemaPromotions.Domain.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CinemaPromotions.Tests;

public class PromotionPersistenceAndServiceTests
{
    private static async Task<(SqliteConnection Connection, DbContextOptions<CinemaPromotionsDbContext> Options)> CreateSqliteInMemoryAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<CinemaPromotionsDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var setupDb = new CinemaPromotionsDbContext(options);
        await setupDb.Database.MigrateAsync();

        return (connection, options);
    }

    [Fact]
    public async Task CreateActivateAndRedeem_PersistsOneToManyDataAcrossContextInstances()
    {
        var (connection, options) = await CreateSqliteInMemoryAsync();
        await using var _ = connection;

        Guid promotionId;

        await using (var writeDb = new CinemaPromotionsDbContext(options))
        {
            var service = new PromotionApplicationService(writeDb, NullLogger<PromotionApplicationService>.Instance);

            var created = await service.CreateAsync(new CreatePromotionRequest("POPCORN15", 15, 2), CancellationToken.None);
            promotionId = created.Id;

            await service.ActivateAsync(promotionId, CancellationToken.None);
            await service.RedeemAsync(promotionId, new RedeemPromotionRequest("Олександр Коваль"), CancellationToken.None);
            await service.RedeemAsync(promotionId, new RedeemPromotionRequest("Марія Бондар"), CancellationToken.None);
        }

        // Повторне читання новим DbContext (імітація перезапуску API)
        await using (var readDb = new CinemaPromotionsDbContext(options))
        {
            var service = new PromotionApplicationService(readDb, NullLogger<PromotionApplicationService>.Instance);
            PromotionResponse? restored = await service.GetByIdAsync(promotionId, CancellationToken.None);

            Assert.NotNull(restored);
            Assert.Equal("POPCORN15", restored.Code);
            Assert.Equal("Exhausted", restored.Status);
            Assert.Equal(2, restored.UsagesCount);
            Assert.Equal(0, restored.RemainingUsages);
        }
    }

    [Fact]
    public async Task RedeemAsync_WhenPromotionLimitExceeded_ThrowsConflictAndDoesNotPersistExtraUsage()
    {
        var (connection, options) = await CreateSqliteInMemoryAsync();
        await using var _ = connection;

        await using var db = new CinemaPromotionsDbContext(options);
        var service = new PromotionApplicationService(db, NullLogger<PromotionApplicationService>.Instance);

        var created = await service.CreateAsync(new CreatePromotionRequest("VIP30", 30, 1), CancellationToken.None);
        await service.ActivateAsync(created.Id, CancellationToken.None);
        await service.RedeemAsync(created.Id, new RedeemPromotionRequest("Ігор Мельник"), CancellationToken.None);

        var ex = await Assert.ThrowsAsync<DomainRuleViolationException>(() =>
            service.RedeemAsync(created.Id, new RedeemPromotionRequest("Анна Шевченко"), CancellationToken.None));

        Assert.Equal("PromotionLimitReached", ex.RuleName);

        PromotionResponse? finalState = await service.GetByIdAsync(created.Id, CancellationToken.None);
        Assert.NotNull(finalState);
        Assert.Equal(1, finalState.UsagesCount);
    }
}
