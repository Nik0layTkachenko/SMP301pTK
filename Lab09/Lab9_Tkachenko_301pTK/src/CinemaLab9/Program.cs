using System.Text;
using CinemaLab9.Extensions;
using CinemaLab9.Models;
using CinemaLab9.Services;

Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("============================================================");
Console.WriteLine("Лабораторна робота №9: Модульне тестування у C# (xUnit)");
Console.WriteLine("Виконав: Ткаченко Микола Віталійович | Група: 301-пТК | Варіант 4");
Console.WriteLine("Предметна область: Кінотеатр (.NET 10 / C# 14)");
Console.WriteLine("============================================================
");

Action<string> logger = msg => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {msg}");

var cinemaService = new CinemaService(logger);
var receiptService = new ReceiptService(new ConsoleNotificationSender());
var statisticsService = new StatisticsService();

cinemaService.TicketPurchased += receiptService.Handle;
cinemaService.TicketPurchased += statisticsService.Handle;

var hall = new Hall(1, "Зал IMAX", rowsCount: 5, seatsPerRow: 10);
var screening = new Screening(1, "Дюна: Частина друга", hall, new DateTime(2026, 12, 5, 19, 0, 0), 200m);

cinemaService.AddScreening(screening);
cinemaService.PurchaseTicket(screening, "Олександр Коваль", 2, 4, "Regular", PricingPolicies.Regular);

Console.WriteLine();
Console.WriteLine(screening.GetSummary());
Console.WriteLine($"Статистика: продано {statisticsService.TicketsSoldCount} квиток(ів) на суму {statisticsService.TotalRevenue} грн.");
Console.WriteLine("
Для запуску автоматизованих тестів виконайте команду: dotnet test");
