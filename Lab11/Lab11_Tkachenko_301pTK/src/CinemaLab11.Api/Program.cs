using CinemaLab11.Api.Contracts;
using CinemaLab11.Domain.Abstractions;
using CinemaLab11.Domain.Application;
using CinemaLab11.Domain.Exceptions;
using CinemaLab11.Domain.Infrastructure;
using CinemaLab11.Domain.Models;
using CinemaLab11.Domain.Services;

var builder = WebApplication.CreateBuilder(args);

// Підключення OpenAPI (генерує /openapi/v1.json у середовищі Development)
builder.Services.AddOpenApi();

// Реєстрація сервісів предметної області та прикладного рівня з Лабораторної №10 через DI
builder.Services.AddSingleton<StatisticsService>();
builder.Services.AddSingleton<CinemaService>(sp =>
{
    var stats = sp.GetRequiredService<StatisticsService>();
    var service = new CinemaService();
    service.TicketPurchased += stats.Handle;

    // Початкові демонстраційні дані в оперативній пам'яті
    var s1 = service.CreateScreening(
        "Дюна: Частина друга",
        "Зал IMAX",
        rowsCount: 5,
        seatsPerRow: 10,
        startTime: new DateTime(2026, 12, 15, 19, 0, 0),
        basePrice: 220m);

    var s2 = service.CreateScreening(
        "Інтерстеллар",
        "Зал Комфорт",
        rowsCount: 4,
        seatsPerRow: 8,
        startTime: new DateTime(2026, 12, 15, 21, 30, 0),
        basePrice: 180m);

    // Один сеанс переводимо у статус InProgress для демонстрації фільтрації ?status=
    s2.StartScreening();

    return service;
});

builder.Services.AddSingleton<IReceiptSender, ConsoleReceiptSender>();
builder.Services.AddTransient<ITicketApplicationService, TicketApplicationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Службовий endpoint перевірки працездатності API
app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "CinemaLab11.Api",
    student = "Ткаченко Микола Віталійович (301-пТК, Варіант 4)"
}))
.WithName("HealthCheck");

// 1. GET /screenings (підтримує додаткову фільтрацію за параметром ?status=Scheduled|InProgress|Finished)
app.MapGet("/screenings", (string? status, CinemaService cinemaService) =>
{
    ScreeningStatus? parsedStatus = null;

    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<ScreeningStatus>(status, ignoreCase: true, out var statusValue))
        {
            return Results.BadRequest(new
            {
                error = $"Некоректний статус "{status}". Допустимі значення: Scheduled, InProgress, Finished."
            });
        }

        parsedStatus = statusValue;
    }

    var screenings = cinemaService
        .GetScreenings(parsedStatus)
        .Select(ScreeningResponse.FromDomain)
        .ToList();

    return Results.Ok(screenings);
})
.WithName("GetScreenings");

// 2. GET /screenings/{id} — отримання одного сеансу (200 OK або 404 Not Found)
app.MapGet("/screenings/{id:int}", (int id, CinemaService cinemaService) =>
{
    Screening? screening = cinemaService.GetScreeningById(id);

    if (screening is null)
    {
        return Results.NotFound(new
        {
            error = $"Сеанс із ідентифікатором #{id} не знайдено."
        });
    }

    return Results.Ok(ScreeningResponse.FromDomain(screening));
})
.WithName("GetScreeningById");

// 3. POST /screenings — створення нового сеансу через CreateScreeningRequest (201 Created або 400 Bad Request)
app.MapPost("/screenings", (CreateScreeningRequest request, CinemaService cinemaService) =>
{
    try
    {
        Screening created = cinemaService.CreateScreening(
            request.MovieTitle,
            request.HallName,
            request.RowsCount,
            request.SeatsPerRow,
            request.StartTime,
            request.BasePrice);

        var response = ScreeningResponse.FromDomain(created);
        return Results.Created($"/screenings/{created.Id}", response);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateScreening");

// 4. POST /screenings/{id}/reservations — бронювання місця через ReserveSeatRequest
// Повертає 201 Created, 400 Bad Request, 404 Not Found або 409 Conflict
app.MapPost("/screenings/{id:int}/reservations", (
    int id,
    ReserveSeatRequest request,
    ITicketApplicationService ticketAppService) =>
{
    try
    {
        Ticket ticket = ticketAppService.BookSeatByScreeningId(
            screeningId: id,
            customerName: request.CustomerName,
            row: request.Row,
            seat: request.Seat,
            tariffName: request.Tariff);

        var response = ReservationResponse.FromDomain(ticket);
        return Results.Created($"/screenings/{id}/reservations/{ticket.TicketId}", response);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (DomainRuleViolationException ex)
    {
        return Results.Conflict(new
        {
            error = ex.Message,
            rule = ex.RuleName,
            screeningId = ex.ScreeningId,
            row = ex.Row,
            seat = ex.Seat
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
