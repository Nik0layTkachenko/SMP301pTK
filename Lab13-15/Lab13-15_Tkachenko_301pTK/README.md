# CinemaPromotions — Модуль промокодів для кінотеатру (.NET 10)

**Лабораторні роботи №13–15 (Командний/індивідуальний мініпроєкт)**  
**Автор:** Ткаченко Микола Віталійович, студент групи **301-пТК**  
**Варіант:** 4 — Кінотеатр (промокоди для сеансів)  
**Версія релізу:** `v1.0.0`

---

## 1. Опис та функціональність

ASP.NET Core Minimal API для керування промокодами на квитки в кінотеатрі з постійним збереженням у базі даних **SQLite** через **Entity Framework Core 10**.

Основні можливості:
- Створення промокодів (`POST /promotions`) із валідацією коду, відсотка знижки (1–100%) та ліміту використань.
- Активація промокоду (`POST /promotions/{id}/activate`).
- Використання промокоду відвідувачем (`POST /promotions/{id}/redeem`) із фіксацією дочірніх записів `PromotionUsage` (зв’язок **1 → N**).
- Перегляд списку промокодів із фільтрацією за статусом (`GET /promotions?status=Active`) та деталей конкретного промокоду (`GET /promotions/{id}`).
- Дотримання бізнес-правила предметної області: промокод неможливо використати до активації або після вичерпання ліміту (повертається `409 Conflict`, стан не змінюється).

Детальна специфікація, схема бази даних та перелік Git Issues наведені у файлі [`docs/project-plan.md`](docs/project-plan.md).

---

## 2. Структура репозиторію

```text
CinemaPromotions.sln
├── .github/workflows/dotnet.yml          # GitHub Actions CI (restore, build, test)
├── docs/project-plan.md                  # План проєкту, ER-схема, API-контракт, Issues (ЛР №13)
├── src/
│   ├── CinemaPromotions.Domain/          # Інкапсульовані доменні сутності та бізнес-правила
│   └── CinemaPromotions.Api/             # Minimal API, EF Core 10 SQLite, міграції, .http-файл
└── tests/
    └── CinemaPromotions.Tests/           # Модульні та SQLite-тести (xUnit)
```

---

## 3. Залежності та вимоги

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- `Microsoft.AspNetCore.OpenApi` `10.0.0`
- `Microsoft.EntityFrameworkCore.Sqlite` `10.0.0`
- `Microsoft.EntityFrameworkCore.Design` `10.0.0`
- `xUnit` `2.9.3`
- Інструмент EF Core CLI (для створення нових міграцій): `dotnet tool install --global dotnet-ef --version "10.*"`

---

## 4. Локальний запуск, міграції та тести

### Відновлення пакетів та застосування міграцій
```bash
dotnet restore
dotnet ef database update --project src/CinemaPromotions.Api
```

### Запуск Web API
```bash
dotnet run --project src/CinemaPromotions.Api
```
Після запуску API доступний за адресою `http://localhost:5080`, а документ OpenAPI — за адресою `http://localhost:5080/openapi/v1.json`.

### Запуск автоматизованих тестів
```bash
dotnet test --verbosity normal
```

---

## 5. Приклади HTTP-запитів

Повний набір запитів для Visual Studio / Rider / VS Code міститься у файлі [`src/CinemaPromotions.Api/CinemaPromotions.Api.http`](src/CinemaPromotions.Api/CinemaPromotions.Api.http).

### Створення промокоду (`201 Created`)
```http
POST http://localhost:5080/promotions
Content-Type: application/json

{
  "code": "WINTER20",
  "discountPercent": 20,
  "maxUsages": 2
}
```

### Активація промокоду (`200 OK`)
```http
POST http://localhost:5080/promotions/{id}/activate
```

### Використання промокоду (`201 Created` або `409 Conflict` до активації / після ліміту)
```http
POST http://localhost:5080/promotions/{id}/redeem
Content-Type: application/json

{
  "customerName": "Олександр Коваль"
}
```

### Перегляд списку промокодів (`200 OK`)
```http
GET http://localhost:5080/promotions?status=Active
```

---

## 6. Continuous Integration та Release

- **CI:** Workflow [`.github/workflows/dotnet.yml`](.github/workflows/dotnet.yml) автоматично запускає `dotnet restore`, `dotnet build --configuration Release` та `dotnet test --configuration Release` при кожному `push` та `pull_request` у гілку `main`.
- **Release:** Завершена версія позначена тегом `v1.0.0` і оформлена як GitHub Release.
