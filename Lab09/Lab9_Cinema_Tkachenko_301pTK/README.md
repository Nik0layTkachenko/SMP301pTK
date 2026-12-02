# Лабораторна робота №9
**Тема:** Модульне тестування у C# (Unit Testing)  
**Студент:** Ткаченко Микола Віталійович  
**Група:** 301-пТК  
**Варіант:** 4 (Предметна область: Кінотеатр)  
**Версія .NET:** .NET 10 (C# 14)

## Структура рішення
- `src/CinemaLab9/` — основний проєкт предметної області «Кінотеатр» (`Hall`, `Screening`, `Ticket`, `CinemaService`, `ReceiptService`, `StatisticsService`, `INotificationSender`).
- `tests/CinemaLab9.Tests/` — тестовий проєкт на основі **xUnit**:
  - `ScreeningBookingTests.cs` — перевірка бронювання вільного місця, зменшення кількості вільних місць, параметризований тест `[Theory]` для нульових і від'ємних номерів місць, заборона повторного бронювання (`DomainRuleViolationException`) та продажу після початку сеансу (`InvalidOperationException`).
  - `CinemaEventsAndNotificationsTests.cs` — перевірка відсутності події `TicketPurchased` при помилці, коректного спрацьовування при успішному продажі, а також тестування двох підписників (`ReceiptService`, `StatisticsService`) із fake-сервісом сповіщень (`FakeNotificationSender`).
  - `Fakes/FakeNotificationSender.cs` — тестова fake-реалізація інтерфейсу `INotificationSender`.

## Запуск тестів
```bash
dotnet test
```
