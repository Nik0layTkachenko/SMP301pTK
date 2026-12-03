using CinemaLab12.Api.Contracts;
using CinemaLab12.Api.Persistence;
using CinemaLab12.Domain.Abstractions;
using CinemaLab12.Domain.Exceptions;
using CinemaLab12.Domain.Infrastructure;
using CinemaLab12.Domain.Models;
using CinemaLab12.Domain.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// OpenAPI (/openapi/v1.json у середовищі Development)
builder.Services.AddOpenApi();

// Підключення EF Core 10 + SQLite (DbContext реєструється з часом життя Scoped)
string connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

builder.Services.AddDbContext<CinemaDbContext>(options =>
    options.UseSqlite(connectionString));

// Залежності з Лабораторної №10
builder.Services.AddSingleton<IReceiptSender, ConsoleReceiptSender>();

var app = builder.Build();

// Застосування міграцій під час старту, щоб файл SQLite завжди був актуальним
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CinemaDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    database = "SQLite (EF Core 10)",
    student = "Ткаченко Микола Віталійович (301-пТК, Варіант 4)"
}))
.WithName("HealthCheck");

// 1. GET /screenings — асинхронне читання з SQLite з Include, AsNoTracking() та фільтрацією ?status= через LINQ to Entities
app.MapGet("/screenings", async (
    string? status,
    CinemaDbContext db,
    CancellationToken cancellationToken) =>
{
    IQueryable<ScreeningRow> query = db.Screenings
        .AsNoTracking()
        .Include(s => s.Tickets);

    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<ScreeningStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            return Results.BadRequest(new
            {
                error = $"Некоректний статус "{status}". Допустимі значення: Scheduled, InProgress, Finished."
            });
        }

        string statusFilter = parsedStatus.ToString();
        query = query.Where(s => s.Status == statusFilter);
    }

    List<ScreeningRow> screenings = await query
        .OrderBy(s => s.StartTime)
        .ToListAsync(cancellationToken);

    var response = screenings
        .Select(ScreeningResponse.FromRow)
        .ToList();

    return Results.Ok(response);
})
.WithName("GetScreenings");

// 2. GET /screenings/{id:guid} — отримання одного сеансу разом із пов'язаними квитками (AsNoTracking + Include)
app.MapGet("/screenings/{id:guid}", async (
    Guid id,
    CinemaDbContext db,
    CancellationToken cancellationToken) =>
{
    ScreeningRow? screening = await db.Screenings
        .AsNoTracking()
        .Include(s => s.Tickets)
        .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    if (screening is null)
    {
        return Results.NotFound(new
        {
            error = $"Сеанс із ідентифікатором {id} не знайдено."
        });
    }

    return Results.Ok(ScreeningResponse.FromRow(screening));
})
.WithName("GetScreeningById");

// 3. POST /screenings — валідація через доменні сутності Hall/Screening та збереження ScreeningRow у SQLite
app.MapPost("/screenings", async (
    CreateScreeningRequest request,
    CinemaDbContext db,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    try
    {
        // Перевірка правил предметної області через інкапсульовані доменні класи
        var domainHall = new Hall(1, request.HallName, request.RowsCount, request.SeatsPerRow);
        var domainScreening = new Screening(1, request.MovieTitle, domainHall, request.StartTime, request.BasePrice);

        var row = new ScreeningRow
        {
            Id = Guid.NewGuid(),
            MovieTitle = domainScreening.MovieTitle,
            HallName = domainScreening.Hall.Name,
            RowsCount = domainScreening.Hall.RowsCount,
            SeatsPerRow = domainScreening.Hall.SeatsPerRow,
            StartTime = domainScreening.StartTime,
            BasePrice = domainScreening.BasePrice,
            Status = domainScreening.Status.ToString()
        };

        db.Screenings.Add(row);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Створено сеанс {ScreeningId} ({MovieTitle}) та збережено в SQLite",
            row.Id,
            row.MovieTitle);

        return Results.Created($"/screenings/{row.Id}", ScreeningResponse.FromRow(row));
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateScreening");

// 4. POST /screenings/{id:guid}/reservations — бронювання місця та збереження дочірнього TicketRow у SQLite
app.MapPost("/screenings/{id:guid}/reservations", async (
    Guid id,
    ReserveSeatRequest request,
    CinemaDbContext db,
    IReceiptSender receiptSender,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    ScreeningRow? screeningRow = await db.Screenings
        .Include(s => s.Tickets)
        .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    if (screeningRow is null)
    {
        return Results.NotFound(new
        {
            error = $"Сеанс із ідентифікатором {id} не знайдено."
        });
    }

    try
    {
        // Відновлюємо доменний об'єкт Screening для перевірки всіх бізнес-правил без зміни його інкапсуляції
        var domainHall = new Hall(1, screeningRow.HallName, screeningRow.RowsCount, screeningRow.SeatsPerRow);
        var domainScreening = new Screening(1, screeningRow.MovieTitle, domainHall, screeningRow.StartTime, screeningRow.BasePrice);

        foreach (var existingTicket in screeningRow.Tickets)
        {
            domainScreening.ReserveSeat(existingTicket.Row, existingTicket.Number);
        }

        if (string.Equals(screeningRow.Status, ScreeningStatus.InProgress.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            domainScreening.StartScreening();
        }
        else if (string.Equals(screeningRow.Status, ScreeningStatus.Finished.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            domainScreening.FinishScreening();
        }

        string normalizedTariff = string.IsNullOrWhiteSpace(request.Tariff) ? "Regular" : request.Tariff.Trim();
        Func<decimal, decimal> priceModifier = PricingPolicies.Resolve(normalizedTariff);
        decimal finalPrice = priceModifier(domainScreening.BasePrice);

        // Виконуємо доменну перевірку й бронювання місця
        domainScreening.ReserveSeat(request.Row, request.Number);

        // Перевіряємо інваріанти квитка через доменний конструктор Ticket
        var domainTicket = new Ticket(
            ticketId: screeningRow.Tickets.Count + 1,
            screening: domainScreening,
            customerName: request.CustomerName,
            row: request.Row,
            seat: request.Number,
            modifierName: normalizedTariff,
            finalPrice: finalPrice);

        var ticketRow = new TicketRow
        {
            Id = Guid.NewGuid(),
            ScreeningRowId = screeningRow.Id,
            CustomerName = domainTicket.CustomerName,
            Row = domainTicket.Row,
            Number = domainTicket.Seat,
            Tariff = domainTicket.ModifierName,
            FinalPrice = domainTicket.FinalPrice,
            PurchasedAt = domainTicket.PurchaseTime
        };

        db.Tickets.Add(ticketRow);
        await db.SaveChangesAsync(cancellationToken);

        receiptSender.SendReceipt(
            ticketRow.CustomerName,
            $"Квиток {ticketRow.Id} на "{screeningRow.MovieTitle}" ({screeningRow.HallName}), ряд {ticketRow.Row}, місце {ticketRow.Number}, сума {ticketRow.FinalPrice} грн.");

        logger.LogInformation(
            "Збережено квиток {TicketId} у SQLite для сеансу {ScreeningId} (ряд {Row}, місце {Number})",
            ticketRow.Id,
            screeningRow.Id,
            ticketRow.Row,
            ticketRow.Number);

        return Results.Created(
            $"/screenings/{screeningRow.Id}/reservations/{ticketRow.Id}",
            TicketResponse.FromRow(ticketRow));
    }
    catch (DomainRuleViolationException ex)
    {
        logger.LogWarning(
            "Конфлікт бронювання в SQLite для сеансу {ScreeningId}: місце (ряд {Row}, місце {Number}) вже зайняте",
            screeningRow.Id,
            request.Row,
            request.Number);

        return Results.Conflict(new
        {
            error = ex.Message,
            rule = ex.RuleName,
            row = ex.Row,
            number = ex.Seat
        });
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("ReserveSeat");

app.Run();
