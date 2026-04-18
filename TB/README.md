# АИС учета и контроля инструктажей по технике безопасности

Desktop-приложение на `C#`, `.NET 8`, `Avalonia UI`, `PostgreSQL`, `Entity Framework Core`, `MVVM`, `Serilog`.

Тема проекта:

> Разработка автоматизированной информационной системы учета и контроля прохождения инструктажей по технике безопасности для сотрудников и учащихся школы на примере МБОУ “СОШ № 2” с. Александров-Гай.

## Возможности

- авторизация по логину и паролю;
- роли: администратор, директор, ответственный по охране труда, классный руководитель, просмотр;
- CRUD для сотрудников, учащихся, классов, должностей, видов инструктажей, пользователей;
- журнал инструктажей;
- контроль просроченных и истекающих инструктажей;
- поиск, фильтрация, сортировка;
- формирование отчетов;
- экспорт отчетов в `PDF` и `Excel`;
- логирование действий и ошибок;
- seed-данные и EF Core migrations.

## Структура solution

- `TB.csproj` — Avalonia UI / Presentation
- `src/TB.Domain` — доменные сущности и перечисления
- `src/TB.Application` — DTO, интерфейсы, контракты сервисов
- `src/TB.Infrastructure` — EF Core, PostgreSQL, сервисы, репозитории, миграции, seed
- `tests/TB.Tests` — базовые unit tests

## Требования

- .NET SDK 8.0+
- PostgreSQL 14+

## Запуск

1. Создайте базу данных PostgreSQL или дайте пользователю права на создание БД.
2. Скопируйте `appsettings.json.example` в `appsettings.json`, если хотите использовать свои параметры.
3. Укажите строку подключения:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=tb_school_safety;Username=postgres;Password=postgres"
}
```

4. В корне проекта выполните:

```bash
dotnet restore
dotnet build TB.Safety.sln
dotnet run --project TB.csproj
```

При первом запуске приложение:

- применит миграции;
- создаст структуру БД;
- заполнит БД начальными данными.

## Тестовый администратор

- `login`: `admin`
- `password`: `admin123`

Пароль хранится только в виде хэша `BCrypt`.

## Миграции

Локальный EF Tool добавлен через `dotnet-tools.json`.

Применить миграции вручную можно так:

```bash
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/TB.Infrastructure/TB.Infrastructure.csproj --startup-project TB.csproj
```

## Тесты

```bash
dotnet test tests/TB.Tests/TB.Tests.csproj
```

## Отчеты и экспорт

Экспортируемые файлы сохраняются в каталог:

- `bin/<Configuration>/net8.0/Exports`

Логи приложения сохраняются в:

- `bin/<Configuration>/net8.0/Logs`
