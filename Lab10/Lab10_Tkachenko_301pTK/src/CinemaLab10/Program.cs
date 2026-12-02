using System.Text;
using CinemaLab10.Abstractions;
using CinemaLab10.Application;
using CinemaLab10.Exceptions;
using CinemaLab10.Extensions;
using CinemaLab10.Infrastructure;
using CinemaLab10.Models;
using CinemaLab10.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("============================================================");
Console.WriteLine("Лабораторна робота №10: SOLID, Dependency Injection та Logging");
Console.WriteLine("Виконав: Ткаченко Микола Віталійович | Група: 301-пТК | Варіант 4");
Console.WriteLine("Предметна область: Кінотеатр (.NET 10 / C# 14)");
Console.WriteLine("============================================================
");

// =========================================================================
// ЧАСТИНА 1: Composition Root із реалізацією ConsoleReceiptSender
// =========================================================================
Console.WriteLine("--- Сценарій 1: DI-контейнер із ConsoleReceiptSender ---");

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

// Налаштування консольного логування
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "[HH:mm:ss] ";
});

// Реєстрація залежностей у IServiceCollection
builder.Services.AddSingleton<CinemaService>(_ => new CinemaService());
builder.Services.AddTransient<IReceiptSender, ConsoleReceiptSender>();
builder.Services.AddTransient<ITicketApplicationService, TicketApplicationService>();

using IHost consoleHost = builder.Build();

var cinemaService = consoleHost.Services.GetRequiredService<CinemaService>();
var ticketAppService = consoleHost.Services.GetRequiredService<ITicketApplicationService>();

var hall = new Hall(1, "Зал IMAX", rowsCount: 4, seatsPerRow: 5); // 20 місць
var screening = new Screening(1, "Дюна: Частина друга", hall, new DateTime(2026, 12, 12, 19, 0, 0), 220m);
cinemaService.AddScreening(screening);

// 1.1. Успішне бронювання вільного місця
Console.WriteLine("
1) Успішний сценарій: бронювання вільного місця (ряд 2, місце 4):");
ticketAppService.BookSeat(screening, "Олександр Коваль", row: 2, seat: 4, "Regular", PricingPolicies.Regular);
Console.WriteLine($"   Стан сеансу після успішної операції: {screening.GetSummary()}");

// 1.2. Помилковий сценарій: спроба бронювання вже зайнятого місця (ряд 2, місце 4)
Console.WriteLine("
2) Помилковий сценарій: повторне бронювання зайнятого місця (ряд 2, місце 4):");
try
{
    ticketAppService.BookSeat(screening, "Анна Шевченко", row: 2, seat: 4, "Weekend", PricingPolicies.Weekend);
}
catch (DomainRuleViolationException ex)
{
    Console.WriteLine($"   Перехоплено виняток [{ex.RuleName}]: {ex.Message}");
}
Console.WriteLine($"   Стан сеансу після помилки (без змін): {screening.GetSummary()}
");

// =========================================================================
// ЧАСТИНА 2: Заміна реалізації IReceiptSender на InMemoryReceiptSender
// БЕЗ ЖОДНИХ ЗМІН у коді TicketApplicationService (демонстрація OCP та DIP)
// =========================================================================
Console.WriteLine("--- Сценарій 2: Заміна реалізації на InMemoryReceiptSender без змін сервісу ---");

HostApplicationBuilder inMemoryBuilder = Host.CreateApplicationBuilder(args);
inMemoryBuilder.Logging.ClearProviders();
inMemoryBuilder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "[HH:mm:ss] ";
});

inMemoryBuilder.Services.AddSingleton<CinemaService>(_ => new CinemaService());
inMemoryBuilder.Services.AddSingleton<InMemoryReceiptSender>();
inMemoryBuilder.Services.AddSingleton<IReceiptSender>(sp => sp.GetRequiredService<InMemoryReceiptSender>());
inMemoryBuilder.Services.AddTransient<ITicketApplicationService, TicketApplicationService>();

using IHost inMemoryHost = inMemoryBuilder.Build();

var inMemoryCinema = inMemoryHost.Services.GetRequiredService<CinemaService>();
var inMemoryAppService = inMemoryHost.Services.GetRequiredService<ITicketApplicationService>();
var memoryReceipts = inMemoryHost.Services.GetRequiredService<InMemoryReceiptSender>();

var screening2 = new Screening(2, "Інтерстеллар", new Hall(2, "Зал Комфорт", 3, 5), new DateTime(2026, 12, 13, 20, 30, 0), 180m);
inMemoryCinema.AddScreening(screening2);

inMemoryAppService.BookSeat(screening2, "Марія Бондар", row: 1, seat: 3, "Student", PricingPolicies.Student);

Console.WriteLine($"
   Кількість квитанцій у InMemoryReceiptSender: {memoryReceipts.SentReceipts.Count}");
foreach (var receipt in memoryReceipts.SentReceipts)
{
    Console.WriteLine($"   [InMemory] Отримувач: {receipt.Recipient} | Повідомлення: {receipt.Message}");
}
