# Лабораторна робота №10
**Тема:** Принципи SOLID, Dependency Injection та Logging  
**Студент:** Ткаченко Микола Віталійович  
**Група:** 301-пТК  
**Варіант:** 4 (Предметна область: Кінотеатр)  
**Версія .NET:** .NET 10 (C# 14)

## Виконані вимоги (Варіант 4)
1. **Прикладний сервіс `TicketApplicationService`** (`Application/TicketApplicationService.cs`):
   - Координує операцію бронювання місця (`BookSeat`), залишаючи всі предметні інваріанти в доменній сутності `Screening`.
   - Залежності (`CinemaService`, `IReceiptSender`, `ILogger<TicketApplicationService>`) передаються через конструктор (Constructor Injection).
2. **Абстракція `IReceiptSender` та дві реалізації** (`Abstractions/`, `Infrastructure/`):
   - `ConsoleReceiptSender` — виведення квитанції у консоль.
   - `InMemoryReceiptSender` — збереження надісланих квитанцій у колекції в пам'яті.
3. **DI-контейнер та структуроване логування (`Program.cs`)**:
   - Використано `Microsoft.Extensions.Hosting` (`Host.CreateApplicationBuilder`) та `IServiceCollection`.
   - Застосовано `ILogger<T>` із шаблонами повідомлень (message templates): два повідомлення рівня `Information` та `Warning` при спробі бронювання зайнятого місця.
   - Продемонстровано заміну `ConsoleReceiptSender` на `InMemoryReceiptSender` у Composition Root без змін у `TicketApplicationService` (OCP, DIP).
4. **Автоматизовані тести (`tests/CinemaLab10.Tests`)**:
   - Збережено всі 10 тестів із Лабораторної №9.
   - Додано 3 нові тести в `TicketApplicationServiceTests.cs` із підміною `IReceiptSender` на `InMemoryReceiptSender` (додаткове завдання).

## Запуск
```bash
dotnet run --project src/CinemaLab10
dotnet test
```
