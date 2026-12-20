# News-модуль

Підсистема публікації та перегляду новин для вебзастосунку: редактор створює, редагує й публікує новини через вебінтерфейс, відвідувачі переглядають стрічку та окремі публікації. Виконано як індивідуальне завдання з технологічної практики (тема №3, група КН-41, Рівненський державний гуманітарний університет).

Репозиторій: `https://github.com/SorryCode/news-module` · Образ: `sorrycode/news-module` (Docker Hub).

## Можливості

- **Додавання:** заголовок (до 200), короткий опис (до 500), текст із форматуванням (TinyMCE), категорія, обкладинка JPG/PNG/WebP до 5 МБ, автоматичний slug, чернетка / публікація / **відкладена публікація**.
- **Редагування:** зміна всіх полів і обкладинки, статуси «Чернетка / Опубліковано / В архіві», дата й автор останньої зміни, **м'яке видалення** з підтвердженням і відновленням із кошика.
- **Перегляд:** стрічка у зворотному хронологічному порядку, 10 на сторінку, фільтр за категорією, пошук за заголовком, лічильник переглядів, адаптивна верстка від 360 px; окремий список редактора з усіма статусами та швидкими діями.
- **Доступ:** перегляд — усім; створення, редагування, видалення — лише ролі `Editor` / `Admin` (ASP.NET Core Identity).

## Архітектура

Чотири шари (проєкти в `src/`):

| Шар | Проєкт | Зміст |
|---|---|---|
| Доменна модель | `NewsModule.Domain` | сутності `News`, `Category`, `NewsStatus` |
| Застосунок | `NewsModule.Application` | `NewsService`, DTO, генератор slug, інтерфейси |
| Інфраструктура | `NewsModule.Infrastructure` | EF Core + PostgreSQL, зберігання зображень (SkiaSharp), санітайзер HTML, сідер |
| Представлення | `NewsModule.Web` | Razor Pages, Identity, Serilog, метрики, `/health` |

Тести: `tests/NewsModule.Tests` (NUnit), `tests/NewsModule.E2E` (Playwright), `tests/jmeter` (навантаження).

## Схема контейнерів

```mermaid
flowchart LR
  user((Користувач)) -->|80/443| nginx
  subgraph docker[Docker Compose, мережа backend]
    nginx[Nginx<br/>TLS, заголовки безпеки,<br/>роздача /uploads] --> app[App<br/>ASP.NET Core 8]
    nginx -->|/grafana/| grafana[Grafana]
    app --> db[(PostgreSQL 16)]
    app -->|логи| loki[Loki]
    prometheus[Prometheus] -->|/metrics| app
    grafana --> prometheus
    grafana --> loki
  end
  app --- uploads[(volume uploads)]
  nginx --- uploads
  db --- pgdata[(volume pgdata)]
```

Зовні відкриті лише порти **80/443**. `/metrics` через Nginx недоступний (404), Prometheus і Loki назовні не виставлені, Grafana — за адресою `/grafana/`.

## Швидкий старт (розробка)

Потрібні Docker Desktop і .NET 8 SDK.

```bash
cp .env.example .env          # заповніть значення
docker compose up -d --build  # автоматично підключається docker-compose.override.yml
```

Застосунок: <http://localhost:8080> · Grafana: <http://localhost:3000> · Prometheus: <http://localhost:9090>.
Редактор створюється автоматично зі змінних `SEED_EDITOR_*`; у режимі розробки додаються 24 демонстраційні новини.

Запуск з IDE (Rider / Visual Studio): підніміть лише базу `docker compose up -d db`, а рядок підключення та облікові записи задайте через user-secrets (у репозиторії секретів немає):

```bash
cd src/NewsModule.Web
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=newsmodule;Username=news;Password=<POSTGRES_PASSWORD з .env>"
dotnet user-secrets set "SEED_EDITOR_EMAIL" "editor@example.com"
dotnet user-secrets set "SEED_EDITOR_PASSWORD" "ChangeMe-Editor-123"
dotnet run
```

## Міграції EF Core (одноразово)

Міграції застосовуються автоматично при старті. Початкову міграцію потрібно один раз створити та закомітити:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/NewsModule.Infrastructure --startup-project src/NewsModule.Web
```

Поки міграції немає, застосунок створює схему через `EnsureCreated` і пише про це попередження в журнал.

## Форматування коду

CI перевіряє форматування (`dotnet format whitespace --verify-no-changes`). Перед першим комітом виконайте `dotnet format NewsModule.sln`.

## Тести

```bash
dotnet test tests/NewsModule.Tests                       # модульні
E2E_EDITOR_EMAIL=... E2E_EDITOR_PASSWORD=... BASE_URL=http://localhost:8080 \
  dotnet test tests/NewsModule.E2E                       # наскрізні (потрібен запущений застосунок)
jmeter -n -t tests/jmeter/news-feed.jmx -Jhost=localhost -Jport=8080 -l results.jtl
python3 tests/jmeter/check-results.py results.jtl        # перевірка критеріїв ТУ
```

Перед першим запуском E2E встановіть браузер: `pwsh tests/NewsModule.E2E/bin/Debug/net8.0/playwright.ps1 install chromium`.

## Документація

- [Розгортання та локальний запуск](docs/DEPLOY.md)
- [Змінні середовища](docs/ENV.md)
- [Відкат версії](docs/ROLLBACK.md)
- [Моніторинг: дашборди та сповіщення](docs/MONITORING.md)
- [Звіт про тестування](docs/TEST-REPORT.md)
- [Інструкція редактора](docs/EDITOR-GUIDE.md)
