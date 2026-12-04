using CinemaPromotions.Api.Application;
using CinemaPromotions.Api.Contracts;
using CinemaPromotions.Api.Persistence;
using CinemaPromotions.Domain.Exceptions;
using CinemaPromotions.Domain.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

string connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

builder.Services.AddDbContext<CinemaPromotionsDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<PromotionApplicationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CinemaPromotionsDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    project = "CinemaPromotions API v1.0.0",
    author = "Ткаченко Микола Віталійович (301-пТК, Варіант 4)"
}))
.WithName("HealthCheck");

// 1. GET /promotions (підтримка фільтрації ?status=Draft|Active|Exhausted)
app.MapGet("/promotions", async (
    string? status,
    PromotionApplicationService service,
    CancellationToken cancellationToken) =>
{
    PromotionStatus? parsedStatus = null;
    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<PromotionStatus>(status, ignoreCase: true, out var statusValue))
        {
            return Results.BadRequest(new
            {
                error = $"Некоректний статус "{status}". Допустимі значення: Draft, Active, Exhausted."
            });
        }

        parsedStatus = statusValue;
    }

    var promotions = await service.GetAllAsync(parsedStatus, cancellationToken);
    return Results.Ok(promotions);
})
.WithName("GetPromotions");

// 2. GET /promotions/{id:guid}
app.MapGet("/promotions/{id:guid}", async (
    Guid id,
    PromotionApplicationService service,
    CancellationToken cancellationToken) =>
{
    PromotionResponse? promotion = await service.GetByIdAsync(id, cancellationToken);
    return promotion is null
        ? Results.NotFound(new { error = $"Промокод {id} не знайдено." })
        : Results.Ok(promotion);
})
.WithName("GetPromotionById");

// 3. POST /promotions
app.MapPost("/promotions", async (
    CreatePromotionRequest request,
    PromotionApplicationService service,
    CancellationToken cancellationToken) =>
{
    try
    {
        PromotionResponse created = await service.CreateAsync(request, cancellationToken);
        return Results.Created($"/promotions/{created.Id}", created);
    }
    catch (DomainRuleViolationException ex)
    {
        return Results.Conflict(new { error = ex.Message, rule = ex.RuleName });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreatePromotion");

// 4. POST /promotions/{id:guid}/activate
app.MapPost("/promotions/{id:guid}/activate", async (
    Guid id,
    PromotionApplicationService service,
    CancellationToken cancellationToken) =>
{
    try
    {
        PromotionResponse activated = await service.ActivateAsync(id, cancellationToken);
        return Results.Ok(activated);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (DomainRuleViolationException ex)
    {
        return Results.Conflict(new { error = ex.Message, rule = ex.RuleName });
    }
})
.WithName("ActivatePromotion");

// 5. POST /promotions/{id:guid}/redeem
app.MapPost("/promotions/{id:guid}/redeem", async (
    Guid id,
    RedeemPromotionRequest request,
    PromotionApplicationService service,
    CancellationToken cancellationToken) =>
{
    try
    {
        PromotionUsageResponse usage = await service.RedeemAsync(id, request, cancellationToken);
        return Results.Created($"/promotions/{id}/usages/{usage.Id}", usage);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (DomainRuleViolationException ex)
    {
        return Results.Conflict(new { error = ex.Message, rule = ex.RuleName });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("RedeemPromotion");

app.Run();
