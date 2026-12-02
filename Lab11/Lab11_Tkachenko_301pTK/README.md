# Лабораторна робота №11
**Тема:** Розробка REST API за допомогою ASP.NET Core  
**Студент:** Ткаченко Микола Віталійович  
**Група:** 301-пТК  
**Варіант:** 4 (Предметна область: Кінотеатр)  
**Версія .NET:** .NET 10 (C# 14)

## Структура рішення
- `src/CinemaLab11.Domain/` — бібліотека класів предметної області та прикладного рівня (`Hall`, `Screening`, `Ticket`, `CinemaService`, `TicketApplicationService`, `IReceiptSender`). Колекції в пам'яті захищено від паралельних змін за допомогою `Lock`.
- `src/CinemaLab11.Api/` — ASP.NET Core Minimal API із підключеним пакетом `Microsoft.AspNetCore.OpenApi` (`/openapi/v1.json`) та готовим файлом запитів `CinemaLab11.Api.http`.
- `tests/CinemaLab11.Tests/` — модульні тести xUnit (13 тестів).

## Реалізовані маршрути (Варіант 4 — Кінотеатр)
- `GET /health` — перевірка стану API (`200 OK`).
- `GET /openapi/v1.json` — документ OpenAPI (у середовищі Development).
- `GET /screenings` — список сеансів із підтримкою додаткової фільтрації `?status=Scheduled|InProgress|Finished` (`200 OK` / `400 Bad Request`).
- `GET /screenings/{id}` — один сеанс (`200 OK` / `404 Not Found`).
- `POST /screenings` — створення сеансу через `CreateScreeningRequest` (`201 Created` / `400 Bad Request`).
- `POST /screenings/{id}/reservations` — бронювання місця через `ReserveSeatRequest` (`201 Created` / `400 Bad Request` / `404 Not Found` / `409 Conflict`).

## Запуск
```bash
dotnet run --project src/CinemaLab11.Api
dotnet test
```
