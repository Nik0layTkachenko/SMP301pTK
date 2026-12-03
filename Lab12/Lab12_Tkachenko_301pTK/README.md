# Лабораторна робота №12
**Тема:** Робота з базою даних через Entity Framework Core  
**Студент:** Ткаченко Микола Віталійович  
**Група:** 301-пТК  
**Варіант:** 4 (Предметна область: Кінотеатр)  
**Версія .NET:** .NET 10 (C# 14), EF Core 10, SQLite

## Виконані вимоги (Варіант 4)
1. **Підключення EF Core 10 та SQLite (`CinemaLab12.Api`)**:
   - Додано пакети `Microsoft.EntityFrameworkCore.Sqlite` (10.0.0) та `Microsoft.EntityFrameworkCore.Design` (10.0.0).
   - Рядок підключення винесено в `appsettings.json` (`ConnectionStrings:Default` -> `"Data Source=cinema.db"`).
   - `CinemaDbContext` зареєстровано через `AddDbContext<CinemaDbContext>` (час життя `Scoped`).
2. **Класи збереження та зв'язок один-до-багатьох (`Persistence/`)**:
   - `ScreeningRow` (`Id`, `MovieTitle`, `HallName`, `RowsCount`, `SeatsPerRow`, `StartTime`, `BasePrice`, `Status`, `Tickets`).
   - `TicketRow` (`Id`, `ScreeningRowId` FK, `CustomerName`, `Row`, `Number`, `Tariff`, `FinalPrice`, `PurchasedAt`).
   - Інкапсуляцію доменних класів (`Hall`, `Screening`, `Ticket`) збережено повністю.
3. **Міграції (`Migrations/`) та `.gitignore`**:
   - Створено початкову міграцію `InitialCreate` (додано до Git).
   - У `.gitignore` виключено локальні файли БД (`*.db`, `*.db-shm`, `*.db-wal`), але збережено каталог `Migrations/`.
4. **Асинхронні операції API та додаткове завдання**:
   - `GET /screenings` та `GET /screenings/{id}` використовують `AsNoTracking()`, `Include(s => s.Tickets)`, `ToListAsync`/`FirstOrDefaultAsync` та фільтрацію `?status=` через LINQ to Entities.
   - `POST /screenings` та `POST /screenings/{id}/reservations` перевіряють бізнес-правила через доменні класи та зберігають дані у SQLite через `SaveChangesAsync`.

## Запуск та робота з міграціями
```bash
dotnet ef database update --project src/CinemaLab12.Api
dotnet run --project src/CinemaLab12.Api
dotnet test
```
