# Sentinel

Система мониторинга доступности веб-сервисов и инфраструктурных компонентов. Проект разрабатывается в рамках VK Education с перспективой корпоративного применения.

> **Статус на 24.12.2026:** Sprint 0 — подготовка инфраструктуры. Архитектурный фундамент создан, PostgreSQL успешно запущен. Бизнес-функциональность ещё не реализована.

[Репозиторий проекта](https://github.com/ol1vvvka/sentinel_dashboard)

## Технологический стек

| Компонент | Технология | Статус |
|---|---|---|
| Язык и платформа | C# 14 / .NET 10 LTS | Настроено |
| SDK | 10.0.405, `latestPatch` | Зафиксировано |
| Backend | ASP.NET Core Web API, Controllers | Каркас создан |
| Frontend | Blazor Interactive Server | Каркас создан |
| База данных | PostgreSQL 18.7 | Запуск проверен |
| Контейнеризация | Docker, Docker Compose, WSL 2 | Настроено |
| API | REST / JSON, OpenAPI | OpenAPI подключён, REST-контракты запланированы |
| ORM | EF Core 10, Npgsql | Запланировано |
| Мониторинг | BackgroundService, IHttpClientFactory | Запланировано |
| Тестирование | xUnit, Coverlet | Подключено |
| Интеграционные тесты | Testcontainers | Запланировано |
| Контроль версий | Git, GitHub | Настроено |
| CI/CD | GitHub Actions | Запланировано |

## Архитектура

Clean Architecture, модульный монолит серверной части с отдельным веб-интерфейсом. Domain не зависит от инфраструктуры. API является точкой композиции зависимостей (Composition Root).

### Целевая логическая схема

```mermaid
flowchart TD
    U[Пользователь / браузер] -->|HTTPS / SignalR| UI[Sentinel.Dashboard]
    UI -. REST / JSON .-> API[Sentinel.Api]
    API -. Прикладные сценарии .-> APP[Sentinel.Application]
    APP -. Бизнес-правила .-> D[Sentinel.Domain]
    APP -. Контракты через DI .-> INF[Sentinel.Infrastructure]
    INF -. EF Core / Npgsql .-> DB[(PostgreSQL 18.7)]
    DB --- V[(Docker Named Volume)]
    INF -. Сетевые проверки .-> EXT[Контролируемые сервисы]
```

Пунктир обозначает запланированные взаимодействия, а не реализованные вызовы. Схема отражает поток выполнения, а не направление ссылок между сборками.

### Фактические межпроектные зависимости

```mermaid
flowchart TD
    API[Sentinel.Api] --> APP[Sentinel.Application]
    API --> INF[Sentinel.Infrastructure]
    INF --> APP
    INF --> D[Sentinel.Domain]
    APP --> D
    UT[Sentinel.UnitTests] --> D
    UT --> APP
    IT[Sentinel.IntegrationTests] --> API
    IT --> INF
    UI[Sentinel.Dashboard]
```

Стрелка означает `ProjectReference` от зависимого проекта к зависимости. Всего семь проектов и девять прямых ссылок; циклических зависимостей нет. Dashboard не имеет межпроектных ссылок.

| Проект | Ответственность (целевая) | ProjectReference |
|---|---|---|
| Domain | Сущности, бизнес-правила, доменные исключения | Нет |
| Application | Use cases, интерфейсы репозиториев и внешних сервисов | Domain |
| Infrastructure | Хранение данных, миграции, сетевые проверки, интеграции | Application, Domain |
| Api | Контроллеры, DI, middleware, OpenAPI | Application, Infrastructure |
| Dashboard | Список сервисов, графики, история, отчёты | Нет |
| UnitTests | Модульные тесты | Domain, Application |
| IntegrationTests | Интеграционные тесты | Api, Infrastructure |

### Структура репозитория

```text
Sentinel/
├── Sentinel.Domain/
├── Sentinel.Application/
├── Sentinel.Infrastructure/
├── Sentinel.Api/
├── Sentinel.Dashboard/
├── Sentinel.UnitTests/
├── IntegrationTests/
│   └── Sentinel.IntegrationTests.csproj
├── Sentinel.slnx
├── compose.yaml
├── .env                 # локальный файл, не хранится в Git
├── .env.example
├── .gitignore
├── global.json
├── README.md
└── CHANGELOG.md
```

## Зависимости NuGet

Последний проверенный вывод `dotnet list package`:

| Пакет | Версия | Проекты |
|---|---|---|
| Microsoft.AspNetCore.OpenApi | 10.0.16 | Api |
| Microsoft.AspNetCore.App.Internal.Assets | 10.0.16 | Dashboard (неявная зависимость) |
| Microsoft.NET.Test.Sdk | 17.14.1 | UnitTests, IntegrationTests |
| xunit | 2.9.3 | UnitTests, IntegrationTests |
| xunit.runner.visualstudio | 3.1.4 | UnitTests, IntegrationTests |
| coverlet.collector | 6.0.4 | UnitTests, IntegrationTests |

Domain, Application и Infrastructure пока не имеют дополнительных NuGet-пакетов.

### Планируемые зависимости

| Пакет / технология | Назначение |
|---|---|
| Microsoft.EntityFrameworkCore | ORM |
| Npgsql.EntityFrameworkCore.PostgreSQL | Провайдер PostgreSQL |
| Microsoft.EntityFrameworkCore.Design | Миграции |
| Microsoft.AspNetCore.Mvc.Testing | Тестирование API |
| Testcontainers.PostgreSql | Изолированная тестовая СУБД |
| Serilog | Структурированное логирование |
| OpenTelemetry | Метрики и трассировка |
| ASP.NET Core Identity | Пользователи и роли |
| ApexCharts (кандидат) | Графики |
| ClosedXML (кандидат) | Экспорт Excel |

Версии будут определены при подключении с учётом совместимости.

## Инфраструктура

```mermaid
flowchart TD
    subgraph HOST[Windows — Host]
        VS[Visual Studio / API / Dashboard]
        DC[DBeaver]
        BR[Bruno]
        P[127.0.0.1:5432]
        DC -. Подключение предстоит проверить .-> P
        VS -. Будущее подключение API .-> P
    end
    subgraph DOCKER[Docker Desktop / WSL 2]
        subgraph NET[sentinel_sentinel_network — bridge]
            PG[PostgreSQL 18.7 / sentinel-postgres]
        end
        VOL[(sentinel_postgres_data)]
        PG --- VOL
    end
    P -->|Port mapping| PG
```

| Параметр | Значение |
|---|---|
| Image | `postgres:18.7` |
| Container | `sentinel-postgres` |
| Database | `sentinel` |
| Administrator | `sentinel_admin` |
| Host / port | `127.0.0.1:5432` |
| Network | `sentinel_sentinel_network` |
| Volume | `sentinel_postgres_data` |
| Mount point | `/var/lib/postgresql` |
| PGDATA | `/var/lib/postgresql/18/docker` |
| Restart policy | `unless-stopped` |
| Timezone | `Etc/UTC` |
| Max connections | 100 |
| Shared buffers | 128 MB |
| Page checksums | Enabled |
| Healthcheck | `pg_isready` |
| Interval / timeout | 10s / 5s |
| Retries / start period | 5 / 30s |

Последний запуск подтвердил статус `healthy`. Это проверка готовности сервера, а не проверка пароля или бизнес-запросов.

## Локальный запуск

### Требования

- .NET 10 SDK (см. `global.json`).
- Git, Docker Engine с Docker Compose; на Windows — Docker Desktop с WSL 2.
- Visual Studio с поддержкой .NET 10 либо другой совместимый редактор (необязательно для CLI).
- DBeaver и Bruno — рекомендуемые инструменты разработки.

### Подготовка

```powershell
git clone https://github.com/ol1vvvka/sentinel_dashboard.git
```

```powershell
cd sentinel_dashboard
```

```powershell
Copy-Item .env.example .env
```

Указать в `.env` собственный случайный пароль для `POSTGRES_PASSWORD`. Не публиковать этот файл и не добавлять его в Git. При существующем `.env` не перезаписывать его.

```powershell
docker compose config --quiet
```

```powershell
docker compose up -d
```

```powershell
docker compose ps
```

```powershell
dotnet build
```

Каркасы API и Dashboard можно запускать отдельно из Visual Studio или CLI:

```powershell
dotnet run --project Sentinel.Api/Sentinel.Api.csproj
```

```powershell
dotnet run --project Sentinel.Dashboard/Sentinel.Dashboard.csproj
```

Адреса приложений определяются профилями запуска и выводом терминала. Бизнес-эндпоинты и подключение API к PostgreSQL пока не реализованы.

### Остановка

```powershell
docker compose stop
```

`docker compose down` удаляет контейнеры и сеть, но сохраняет именованный том. **Не используйте `docker compose down -v`, если необходимо сохранить данные:** эта команда удаляет том проекта. Том не заменяет резервное копирование.

## Целевой процесс мониторинга

```mermaid
flowchart TD
    A[BackgroundService: планировщик] --> B[Получение сервисов для проверки]
    B --> C[HTTP / HTTPS запрос]
    C --> D{Проверка успешна?}
    D -->|Да| E[UP]
    D -->|Нет| F[DOWN / ошибка / timeout]
    E --> G[(Сохранение результата)]
    F --> G
    G --> H[Расчёт доступности и метрик]
    H --> I[Dashboard и отчёты]
```

Предполагается сохранять время проверки, статус, HTTP-код, длительность ответа и сведения об ошибке. Модель статусов и критерии успешности будут уточнены в Domain.

## Предварительная модель данных

```mermaid
erDiagram
    MONITORED_SERVICES ||--o{ CHECK_RESULTS : has
    MONITORED_SERVICES ||--o{ INCIDENTS : has
    MONITORED_SERVICES {
        uuid Id PK
        string Name
        string Url
        int CheckInterval
        int Timeout
        bool IsEnabled
        datetime CreatedAt
    }
    CHECK_RESULTS {
        uuid Id PK
        uuid ServiceId FK
        datetime CheckedAt
        string Status
        int ResponseTimeMs
        int StatusCode
        string ErrorMessage
    }
    INCIDENTS {
        uuid Id PK
        uuid ServiceId FK
        datetime StartedAt
        datetime ResolvedAt
        string Status
        string Description
    }
```

Концептуальная ER-модель: таблицы не созданы. Типы ключей, nullable-поля, единицы измерения интервалов, индексы и ограничения будут уточнены при проектировании.

## Roadmap

### 1.0 — VK Education

- [ ] Регистрация контролируемых сервисов.
- [ ] Список сервисов.
- [ ] Поиск и фильтрация.
- [ ] Детальная информация о сервисе.
- [ ] Периодические проверки доступности.
- [ ] Измерение времени ответа.
- [ ] Хранение результатов проверок.
- [ ] Отображение текущего статуса.
- [ ] История состояний.
- [ ] Метрики доступности.
- [ ] Отчёты.

### 2.0 — Professional

- [ ] Уведомления через VK Messenger или MAX и email.
- [ ] Графики и расширенные дашборды.
- [ ] Публичные REST-контракты для интеграций.
- [ ] Дополнительные типы проверок.
- [ ] Пользователи и роли.
- [ ] Экспорт CSV/Excel.
- [ ] История инцидентов.

### 3.0 — Enterprise

Перспективные интеграции: FTP/FTPS, обмены с 1С, heartbeat конвертеров и ботов, TCP, SSL-сертификаты, базы данных и B2B-порталы. Проверки внешних систем должны выполняться только в рамках предоставленных полномочий.

## Архитектурные решения

| ID | Решение | Обоснование |
|---|---|---|
| ADR-001 | .NET 10 LTS | Долгосрочная поддержка |
| ADR-002 | Clean Architecture | Изоляция бизнес-логики |
| ADR-003 | Модульный монолит | Контроль сложности |
| ADR-004 | PostgreSQL | Открытая кроссплатформенная СУБД |
| ADR-005 | Blazor Interactive Server | Единый стек C# |
| ADR-006 | Docker Compose | Воспроизводимость окружения |
| ADR-007 | Named Volume | Независимость данных от контейнера |
| ADR-008 | Loopback binding | Ограничение сетевого доступа |
| ADR-009 | REST API | Независимость интерфейса |
| ADR-010 | xUnit | Автоматизированное тестирование |
| ADR-011 | Conventional Commits | Прозрачная история изменений |
| ADR-012 | global.json | Управление версией SDK |

Таблица представляет реестр решений, а не отдельные утверждённые ADR-документы.

## Инструменты разработки

Версии по отчёту об установке (не являются минимальными требованиями): Visual Studio Community 2026 18.13.2, Docker Desktop 4.103.0, Docker Engine 29.10.2, Docker Compose 5.8.1, WSL 3.0.5.0, DBeaver 26.3.1, Bruno 4.4.0, dotnet-ef 10.0.16, Git 2.56.1.

## Текущее состояние

- [x] Решение и семь проектов .NET 10.
- [x] Межпроектные зависимости.
- [x] Фиксация SDK и настройка Git.
- [x] Docker Compose, сеть, том и Healthcheck.
- [x] Первый успешный запуск PostgreSQL.
- [ ] Подключение через DBeaver и проверка авторизации.
- [ ] Проверка сохранности данных при пересоздании контейнера.
- [ ] Domain Model и прикладные сценарии.
- [ ] EF Core, Npgsql и миграции.
- [ ] Monitoring Engine, бизнес-эндпоинты и Dashboard.
- [ ] Автоматизированные тесты и CI/CD.

### Безопасность и ограничения

Локальный `.env` хранит пароль незашифрованным и исключён из Git. PostgreSQL доступен через loopback-интерфейс хоста. Начальная роль `sentinel_admin` обладает административными правами; отдельная роль приложения с минимальными привилегиями ещё не создана. В журнале инициализации зафиксирован `trust` для локальных подключений внутри контейнера; перед production необходим аудит `pg_hba.conf` и управление секретами. Создание и отправка последнего инфраструктурного коммита ещё не подтверждены.

## История изменений

См. [CHANGELOG.md](CHANGELOG.md). Используются Conventional Commits с русскоязычными описаниями и английскими типами и областями изменений.
