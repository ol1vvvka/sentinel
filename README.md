# Sentinel

Система мониторинга доступности веб-сервисов и инфраструктурных компонентов. Проект разрабатывается в рамках VK Education с перспективой корпоративного применения.

> **Статус на 26.12.2026:** Sprint 1 — Service Management. Реализованы доменная модель, прикладной слой, хранение данных в PostgreSQL, репозиторий и REST API управления контролируемыми сервисами. Задача #17 завершена, PR #28 слит в main. Интеграционные тесты REST API (#18) прошли локально и в GitHub Actions. [PR #29](https://github.com/ol1vvvka/sentinel/pull/29) содержит 61 новый тестовый случай.

[Репозиторий проекта](https://github.com/ol1vvvka/sentinel)

## Текущее состояние

| Компонент | Статус |
|---|---|
| Sprint 0 — Project Setup | Завершён |
| Sprint 1 — Service Management | В процессе завершения |
| Domain Model | Реализовано |
| Application Layer | Реализовано |
| Persistence Layer | Реализовано |
| REST API | Реализовано, локально протестировано |
| HTTP-интеграционные тесты API (#18) | 186/186 тестов прошли в CI для PR #29 |
| PostgreSQL | Настроено |
| Monitoring Engine | Запланировано |
| Dashboard | Создан каркас |
| CI | Настроено |
| CD | Запланировано |

### Результаты последнего локального тестирования

| Категория | Результат |
|---|---:|
| Сборка проектов | 7/7 |
| Тесты xUnit | 186/186 (91 unit + 95 integration) |
| Функциональные сценарии Bruno | 26/26 |
| Проваленные тесты | 0 |
| Пропущенные тесты xUnit | 0 |

Регрессия xUnit и покрытие API повторно проверены 26.12.2026; Bruno 26/26 — отдельный предыдущий прогон от 25.12.2026. Время выполнения зависит от аппаратной конфигурации и состояния окружения.

Успешное прохождение всех сценариев не означает полного покрытия исходного кода или отсутствия дефектов.

## Технологический стек

| Компонент | Технология | Статус |
|---|---|---|
| Язык и платформа | C# 14 / .NET 10 LTS | Используется |
| SDK | 10.0.405, latestPatch | Зафиксировано |
| Backend | ASP.NET Core Web API, Controllers | Реализовано |
| Frontend | Blazor Interactive Server | Каркас |
| База данных | PostgreSQL 18.7 | Используется |
| Контейнеризация | Docker, Docker Compose, WSL 2 | Настроено |
| API | REST / JSON, OpenAPI | Реализовано |
| ORM | EF Core 10, Npgsql | Используется |
| Dependency Injection | Microsoft.Extensions.DependencyInjection | Используется |
| Мониторинг | BackgroundService, IHttpClientFactory | Запланировано |
| Модульные тесты | xUnit, NSubstitute | Используется |
| Покрытие кода | Coverlet | Используется |
| Интеграционные тесты | WebApplicationFactory, Testcontainers | Используется |
| Функциональное тестирование API | Bruno | Используется |
| Контроль версий | Git, GitHub | Настроено |
| CI | GitHub Actions | Настроено |
| Контроль зависимостей | Dependabot | Настроено |

## Архитектура

Clean Architecture, модульный монолит серверной части с отдельным веб-интерфейсом.

Бизнес-логика изолирована от инфраструктуры и транспортного уровня. API является точкой композиции зависимостей (Composition Root).

### Логическая схема

```mermaid
flowchart TD
    U[Пользователь / браузер] -->|HTTPS / SignalR| UI[Sentinel.Dashboard]
    UI -. REST / JSON .-> API[Sentinel.Api]
    BR[Bruno] -->|HTTPS / REST| API
    API --> APP[Sentinel.Application]
    APP --> D[Sentinel.Domain]
    APP --> R[Контракты репозиториев]
    INF[Sentinel.Infrastructure] --> R
    INF --> D
    INF -->|EF Core / Npgsql| DB[(PostgreSQL 18.7)]
    DB --- V[(Docker Named Volume)]
    INF -. Сетевые проверки .-> EXT[Контролируемые сервисы]
```

Пунктир обозначает запланированные взаимодействия. Схема отражает логические связи компонентов, а не исключительно направление ссылок между сборками.

### Межпроектные зависимости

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

Стрелка обозначает ProjectReference от зависимого проекта к зависимости.

Всего семь проектов и девять прямых межпроектных ссылок. Циклических зависимостей нет. Dashboard не имеет межпроектных ссылок и будет взаимодействовать с серверной частью через HTTP API.

| Проект | Ответственность |
|---|---|
| Domain | Сущности, бизнес-правила, ограничения, доменные исключения |
| Application | Прикладные сценарии, DTO, маппинг, контракты репозиториев |
| Infrastructure | Хранение данных, миграции, реализация репозиториев |
| Api | REST-контроллеры, DI, middleware, обработка исключений, OpenAPI |
| Dashboard | Пользовательский интерфейс, графики, история, отчёты |
| UnitTests | Модульные тесты доменного и прикладного слоёв |
| IntegrationTests | Интеграционные тесты инфраструктуры и API |

### Структура репозитория

```text
Sentinel/
├── .github/
│   ├── workflows/
│   │   └── ci.yml
│   └── dependabot.yml
├── Bruno/
│   ├── opencollection.yml
│   ├── local.json
│   └── *.yml
├── Sentinel.Domain/
│   ├── Constants/
│   ├── Entities/
│   └── Exceptions/
├── Sentinel.Application/
│   ├── DTOs/
│   ├── Interfaces/
│   ├── Mappings/
│   ├── Services/
│   └── DependencyInjection.cs
├── Sentinel.Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/
│   │   ├── Migrations/
│   │   └── Repositories/
│   └── DependencyInjection.cs
├── Sentinel.Api/
│   ├── Controllers/
│   ├── Exceptions/
│   └── Program.cs
├── Sentinel.Dashboard/
├── Sentinel.UnitTests/
├── IntegrationTests/
│   ├── Api/
│   ├── DependencyInjection/
│   ├── Fixtures/
│   ├── Infrastructure/
│   ├── Persistence/
│   └── Sentinel.IntegrationTests.csproj
├── Sentinel.slnx
├── compose.yaml
├── .env.example
├── .gitignore
├── global.json
├── README.md
└── CHANGELOG.md
```

Локальный файл `.env` не хранится в Git. В структуре показаны основные компоненты, а не полный перечень файлов.

## Доменная модель

### MonitoredService

Сущность контролируемого сервиса инкапсулирует состояние и правила его изменения.

| Свойство | Тип | Назначение |
|---|---|---|
| Id | Guid | Уникальный идентификатор |
| Name | string | Название сервиса |
| Description | string? | Описание |
| Url | string | Адрес сервиса |
| CheckIntervalSeconds | int | Интервал проверки |
| TimeoutSeconds | int | Таймаут проверки |
| IsEnabled | bool | Признак активности |
| CreatedAt | DateTimeOffset | Дата создания |
| UpdatedAt | DateTimeOffset? | Дата последнего изменения |

### Бизнес-правила

- Название обязательно, максимальная длина — 200 символов.
- Описание необязательно, максимальная длина — 2000 символов.
- URL должен быть абсолютным HTTP- или HTTPS-адресом.
- Максимальная длина нормализованного URL — 2048 символов.
- Интервал проверки и таймаут должны быть положительными.
- Интервал проверки по умолчанию — 60 секунд.
- Таймаут по умолчанию — 10 секунд.
- Новый сервис активен по умолчанию.
- Обновление выполняется только после успешной валидации всех переданных значений.
- Повторное включение, отключение или обновление без изменения данных не изменяет состояние сущности.
- Временные метки формируются в UTC.

Нарушение бизнес-правил приводит к DomainValidationException.

## Прикладной слой

Application Layer реализует сценарии управления контролируемыми сервисами:

- Создание сервиса.
- Получение списка сервисов.
- Получение сервиса по идентификатору.
- Поиск по названию и URL.
- Фильтрация по признаку активности.
- Обновление.
- Удаление.
- Включение и отключение.

Для передачи данных используются отдельные DTO:

| DTO | Назначение |
|---|---|
| MonitoredServiceDto | Представление сервиса |
| CreateMonitoredServiceDto | Создание сервиса |
| UpdateMonitoredServiceDto | Обновление сервиса |

Маппинг реализован явно, без AutoMapper. Прикладной слой не зависит от HTTP, EF Core или конкретной СУБД.

## Хранение данных

Используются EF Core и провайдер Npgsql для PostgreSQL.

### Фактическая модель данных

```mermaid
erDiagram
    MONITORED_SERVICES {
        uuid id PK
        varchar name
        varchar description
        varchar url
        int check_interval_seconds
        int timeout_seconds
        bool is_enabled
        timestamptz created_at
        timestamptz updated_at
    }
```

### Таблица monitored_services

| Столбец | Тип PostgreSQL | Ограничения |
|---|---|---|
| id | uuid | PRIMARY KEY |
| name | varchar(200) | NOT NULL |
| description | varchar(2000) | NULL |
| url | varchar(2048) | NOT NULL |
| check_interval_seconds | integer | NOT NULL, больше 0 |
| timeout_seconds | integer | NOT NULL, больше 0 |
| is_enabled | boolean | NOT NULL |
| created_at | timestamptz | NOT NULL |
| updated_at | timestamptz | NULL |

Ограничения длины согласованы с доменной моделью.

Миграции хранятся в `Sentinel.Infrastructure/Persistence/Migrations`.

### Репозиторий

MonitoredServiceRepository обеспечивает:

- Асинхронный доступ к данным.
- Поддержку CancellationToken.
- Регистронезависимый поиск через PostgreSQL ILIKE.
- Экранирование специальных символов LIKE.
- Фильтрацию по активности.
- Детерминированную сортировку по имени и идентификатору.
- Использование AsNoTracking для операций чтения списков.
- Явное сохранение изменений.

Пагинация, дополнительные индексы и оптимистическая конкурентность пока не реализованы.

## REST API

Локальный HTTPS-адрес:

`https://localhost:7201`

Документация OpenAPI в окружении Development:

`https://localhost:7201/openapi/v1.json`

### Эндпоинты

| Метод | Маршрут | Назначение | Успешный статус |
|---|---|---|---:|
| GET | /api/services | Список, поиск и фильтрация | 200 |
| GET | /api/services/{id} | Получение сервиса | 200 |
| POST | /api/services | Создание | 201 |
| PUT | /api/services/{id} | Обновление | 200 |
| DELETE | /api/services/{id} | Удаление | 204 |
| PATCH | /api/services/{id}/enable | Включение | 200 |
| PATCH | /api/services/{id}/disable | Отключение | 200 |

### Поиск и фильтрация

Поддерживаемые query-параметры:

| Параметр | Тип | Назначение |
|---|---|---|
| searchTerm | string? | Поиск по имени и URL |
| isEnabled | bool? | Фильтрация по активности |

Примеры:

```http
GET /api/services
GET /api/services?searchTerm=github
GET /api/services?isEnabled=true
GET /api/services?searchTerm=github&isEnabled=false
```

### Создание сервиса

```http
POST /api/services
Content-Type: application/json
```

```json
{
  "name": "GitHub API",
  "description": "Сервис для мониторинга",
  "url": "https://api.github.com",
  "checkIntervalSeconds": 60,
  "timeoutSeconds": 10
}
```

При успешном создании возвращается HTTP 201 Created, представление созданного сервиса и заголовок Location.

### Обработка ошибок

Используется глобальный обработчик исключений на основе IExceptionHandler.

| HTTP-статус | Назначение |
|---|---|
| 400 Bad Request | Ошибки валидации и некорректные входные данные |
| 404 Not Found | Отсутствующий ресурс или неподходящий маршрут |
| 500 Internal Server Error | Необработанная серверная ошибка |

Ошибки возвращаются в формате ProblemDetails или ValidationProblemDetails.

Доменные ошибки валидации преобразуются в HTTP 400. Необработанные исключения журналируются без передачи клиенту внутренних подробностей и стека вызовов.

Ответы содержат идентификатор трассировки для диагностики.

Обработка HTTP 500 проверяется в тестовом хосте с имитацией отказа прикладного сервиса: ответ содержит Problem Details и traceId, не раскрывает сообщение исключения, его тип и стек вызовов.

## Зависимости NuGet

Актуальные версии прямых зависимостей по файлам проектов на 26.12.2026.

| Пакет | Версия | Проект |
|---|---|---|
| Microsoft.AspNetCore.OpenApi | 10.0.16 | Api |
| Microsoft.EntityFrameworkCore.Design | 10.0.16 | Api |
| Microsoft.EntityFrameworkCore.Relational | 10.0.16 | Infrastructure |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | Infrastructure |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | Application |
| Microsoft.AspNetCore.App.Internal.Assets | 10.0.16 | Dashboard, неявная |
| Microsoft.NET.Test.Sdk | 17.14.1 | UnitTests, IntegrationTests |
| xunit | 2.9.3 | UnitTests, IntegrationTests |
| xunit.runner.visualstudio | 3.1.4 | UnitTests, IntegrationTests |
| coverlet.collector | 6.0.4 | UnitTests, IntegrationTests |
| NSubstitute | 6.2.0 | UnitTests |
| Testcontainers.PostgreSql | 4.17.0 | IntegrationTests |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.16 | IntegrationTests |

Domain не содержит дополнительных NuGet-зависимостей.

Таблица не включает полный перечень транзитивных зависимостей.

### Планируемые зависимости

| Пакет / технология | Назначение |
|---|---|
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
        API[Sentinel.Api]
        UI[Sentinel.Dashboard]
        DC[DBeaver]
        BR[Bruno]
        P[127.0.0.1:5432]
        BR -->|HTTPS| API
        API --> P
        DC --> P
        UI -. HTTP API .-> API
    end
    subgraph DOCKER[Docker Desktop / WSL 2]
        subgraph NET[sentinel_sentinel_network]
            PG[PostgreSQL 18.7]
        end
        VOL[(sentinel_postgres_data)]
        PG --- VOL
    end
    P -->|Port mapping| PG
```

| Параметр | Значение |
|---|---|
| Image | postgres:18.7 |
| Container | sentinel-postgres |
| Database | sentinel |
| Administrator | sentinel |
| Host / port | 127.0.0.1:5432 |
| Network | sentinel_sentinel_network |
| Volume | sentinel_postgres_data |
| Mount point | /var/lib/postgresql |
| PGDATA | /var/lib/postgresql/18/docker |
| Restart policy | unless-stopped |
| Timezone | Etc/UTC |
| Max connections | 100 |
| Shared buffers | 128 MB |
| Page checksums | Enabled |
| Healthcheck | pg_isready |
| Interval / timeout | 10s / 5s |
| Retries / start period | 5 / 30s |

Подтверждены:

- Запуск PostgreSQL и статус healthy.
- Подключение через DBeaver.
- Авторизация и выполнение SQL-запросов.
- Сохранность данных при пересоздании контейнера.
- Применение миграций EF Core.
- Работа API с PostgreSQL.
- Создание изолированных тестовых контейнеров.

Healthcheck проверяет готовность PostgreSQL, но не заменяет проверку авторизации и бизнес-запросов.

## Локальный запуск

### Требования

- .NET 10 SDK согласно global.json.
- Git.
- Docker Engine с Docker Compose.
- На Windows — Docker Desktop с WSL 2.
- Visual Studio с поддержкой .NET 10 либо другой совместимый редактор.
- DBeaver и Bruno — рекомендуемые инструменты разработки.

### 1. Клонирование репозитория

```powershell
git clone https://github.com/ol1vvvka/sentinel.git
```

```powershell
cd sentinel
```

### 2. Настройка PostgreSQL

```powershell
Copy-Item .env.example .env
```

Указать в `.env` собственный случайный пароль для POSTGRES_PASSWORD.

Не публиковать этот файл и не добавлять его в Git. При существующем `.env` не перезаписывать его.

```powershell
docker compose config --quiet
```

```powershell
docker compose up -d
```

```powershell
docker compose ps
```

Дождаться статуса healthy.

Изменение пароля в `.env` после первоначальной инициализации PostgreSQL не изменяет пароль существующей роли автоматически.

### 3. Настройка строки подключения

Для локальной разработки используется .NET User Secrets.

```powershell
dotnet user-secrets set "ConnectionStrings:SentinelDb" "Host=127.0.0.1;Port=5432;Database=sentinel;Username=sentinel;Password=YOUR_PASSWORD" --project Sentinel.Api
```

Заменить YOUR_PASSWORD фактическим паролем PostgreSQL.

Альтернативный способ: открыть управление User Secrets проекта Sentinel.Api в Visual Studio и указать строку подключения в JSON.

User Secrets предназначены для разработки и не являются зашифрованным хранилищем production-секретов. Не публиковать содержимое хранилища.

### 4. Восстановление зависимостей

```powershell
dotnet restore
```

### 5. Установка инструмента миграций

Если dotnet-ef ещё не установлен:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
```

### 6. Применение миграций

```powershell
dotnet ef database update --project Sentinel.Infrastructure --startup-project Sentinel.Api --context SentinelDbContext -- --environment Development
```

Миграции применяются явно. Автоматическое применение при запуске API пока не настроено.

### 7. Сборка

```powershell
dotnet build
```

### 8. Запуск API

```powershell
dotnet run --project Sentinel.Api --launch-profile https
```

Для доверия локальному сертификату разработки при необходимости:

```powershell
dotnet dev-certs https --trust
```

Проверить адрес API и OpenAPI по выводу терминала.

### 9. Запуск Dashboard

```powershell
dotnet run --project Sentinel.Dashboard
```

Dashboard пока представляет собой каркас будущего пользовательского интерфейса.

### Остановка

Остановить запущенные приложения и выполнить:

```powershell
docker compose stop
```

Команда `docker compose down` удаляет контейнеры и сеть, но сохраняет именованный том.

**Не использовать `docker compose down -v`, если необходимо сохранить данные.**

Именованный том не заменяет резервное копирование.

## Тестирование

### Стратегия тестирования

```mermaid
flowchart TD
    A[Проверки качества Sentinel] --> B[Unit Tests]
    A --> C[Integration Tests]
    A --> D[Bruno API Tests]
    B --> E[Domain]
    B --> F[Application]
    C --> G[Repository / PostgreSQL]
    C --> H[REST API / WebApplicationFactory]
    D --> I[HTTP-контракты]
    D --> J[Бизнес-сценарии]
    D --> K[Негативные сценарии]
```

### Модульные тесты

Проверяются:

- Создание и валидация доменных сущностей.
- Граничные значения.
- Изменение состояния.
- Идемпотентность операций.
- Атомарность обновления.
- DTO и маппинг.
- Прикладные сервисы.
- Взаимодействие с репозиториями.
- Передача CancellationToken.
- Регистрация зависимостей.

Запуск:

```powershell
dotnet test Sentinel.UnitTests
```

### Интеграционные тесты

Используется реальный PostgreSQL в изолированных контейнерах Testcontainers.

Тестовая инфраструктура самостоятельно создаёт временную базу, применяет миграции и очищает данные между тестами.

Проверяются операции репозитория, сохранение данных, поиск, фильтрация, сортировка и изменение состояния.

HTTP-тесты используют `SentinelWebApplicationFactory` (`WebApplicationFactory<Program>`) в среде `Testing` и проходят через контроллер, Application, EF Core/Npgsql и реальную PostgreSQL. Строка подключения заменяется до регистрации инфраструктуры; перед очисткой проверяется соответствие базы `sentinel_tests`, адреса, порта и учётных данных контейнера. Каждый тестовый класс с `IClassFixture<PostgreSqlFixture>` получает собственный контейнер, а тесты внутри класса выполняются последовательно.

Из 95 интеграционных случаев 28 проверяют репозиторий, 6 — DI, 58 — контроллер, 2 — обработчик исключений, 1 — изоляцию тестового хоста. HTTP-сценарии включают CRUD и сохранение в БД, поиск и фильтрацию, идемпотентность активности, HTTP 400/404/500, некорректный JSON, формат Problem Details и атомарность невалидного обновления.

Запуск:

```powershell
dotnet test IntegrationTests/Sentinel.IntegrationTests.csproj
```

Для выполнения необходим запущенный Docker.

### Покрытие API

Для `MonitoredServicesController` и `GlobalExceptionHandler`, включая сгенерированные async state machines, локально подтверждено 100% покрытия строк и ветвлений. Это метрика только указанных классов, а не всей сборки API или решения.

Повторное измерение после сборки:

```powershell
dotnet build
$coverageDir = "TestResults/ApiCoverage-" + (Get-Date -Format "yyyyMMdd-HHmmss")
dotnet test IntegrationTests/Sentinel.IntegrationTests.csproj --no-build --collect:"XPlat Code Coverage" --results-directory $coverageDir
$report = Get-ChildItem $coverageDir -Recurse -Filter coverage.cobertura.xml
[xml]$coverage = Get-Content $report.FullName -Raw -Encoding UTF8
$coverage.coverage.packages.package.classes.class |
    Where-Object { $_.name -like "Sentinel.Api.Controllers.MonitoredServicesController*" -or $_.name -like "Sentinel.Api.Exceptions.GlobalExceptionHandler*" } |
    Format-Table name, 'line-rate', 'branch-rate' -AutoSize
```

Значение `1` в обеих метриках означает 100%. Артефакты `TestResults` не включаются в Git.

### Полное регрессионное тестирование

```powershell
dotnet test
```

При наличии актуальной сборки:

```powershell
dotnet test --no-build
```

### Покрытие кода

```powershell
dotnet test --collect:"XPlat Code Coverage"
```

На предыдущих этапах достигнуто 100% покрытия строк и ветвлений для MonitoredService, MonitoredServiceMapping и MonitoredServiceRepository.

Показатели относятся к конкретным классам и ранее проверенным версиям кода. Актуальное покрытие всего решения требует отдельного измерения.

### Функциональное тестирование REST API

Коллекция Bruno расположена в каталоге `Bruno/` и содержит 26 последовательных сценариев.

Проверяются:

- Получение списка сервисов.
- Создание и получение по идентификатору.
- Независимый поиск по имени и URL.
- Фильтрация активных и отключённых сервисов.
- Обновление.
- Включение и отключение.
- Ошибки доменной валидации.
- Некорректный JSON.
- Некорректные параметры запроса.
- Отсутствующие ресурсы.
- Сохранность состояния после невалидного обновления.
- Удаление и финальная очистка.

Коллекция использует динамический идентификатор serviceId, сохраняемый после создания тестового сервиса.

Для проверки атомарности обновления используется снимок состояния serviceSnapshot. При сравнении временных меток учитывается точность PostgreSQL.

Таймаут каждого HTTP-запроса составляет 10 секунд.

#### Запуск коллекции Bruno

1. Запустить PostgreSQL и Sentinel.Api.
2. Открыть Bruno.
3. Открыть коллекцию из каталога `Bruno/`.
4. Импортировать файл `Bruno/local.json` как окружение.
5. Выбрать окружение local.
6. Проверить значение baseUrl: `https://localhost:7201`.
7. Открыть меню коллекции и выбрать Run.
8. Выбрать все 26 запросов.
9. Установить одну итерацию и сохранить исходную последовательность.
10. Запустить коллекцию.

Ожидаемый результат:

| HTTP-статус | Количество запросов |
|---|---:|
| 200 OK | 11 |
| 201 Created | 1 |
| 204 No Content | 1 |
| 400 Bad Request | 7 |
| 404 Not Found | 6 |
| Всего | 26 |

Последний успешный прогон: 26 из 26 сценариев.

Коллекция создаёт, изменяет и удаляет тестовый сервис. Использовать только локальное или специально выделенное тестовое окружение.

При аварийном завершении прогона до удаления тестовая запись может остаться в базе. Перед повторным запуском необходимо проверить состояние данных.

Bruno дополняет HTTP-интеграционные тесты xUnit на основе WebApplicationFactory; для прогона xUnit отдельный запущенный API и Bruno не требуются.

## CI/CD

GitHub Actions обеспечивает автоматическую проверку изменений.

Конфигурация: `.github/workflows/ci.yml`.

### CI Pipeline

```mermaid
flowchart LR
    A[Push / Pull Request / Manual] --> B[Restore]
    B --> C[Build]
    C --> D[Unit Tests]
    D --> E[Integration Tests]
    E --> F[Dependency Audit]
    F --> G[Quality Gate]
```

Pipeline включает:

- Установку SDK согласно global.json.
- Восстановление NuGet-зависимостей.
- Сборку решения.
- Модульное тестирование.
- Интеграционное тестирование репозитория, DI и HTTP API с PostgreSQL Testcontainers.
- Проверку зависимостей.
- Публикацию результатов тестирования и отчёта аудита.

Автоматический запуск Bruno в CI пока не настроен.

Существующий workflow запускает весь интеграционный проект и собирает покрытие через Coverlet. В [прогоне #18](https://github.com/ol1vvvka/sentinel/actions/runs/51972854172) прошли Release-сборка, 91 модульный и 95 интеграционных тестов, а также аудит NuGet. Отчёты TRX и Cobertura доступны в артефакте `test-results`, отчёт аудита — в `security-report`. Workflow хранит их 30 дней.

CD, автоматическое развёртывание, CodeQL и обязательный порог покрытия кода запланированы на последующие этапы.

## Git Workflow

Разработка ведётся в отдельных feature-ветках.

```mermaid
flowchart LR
    A[GitHub Issue] --> B[Feature Branch]
    B --> C[Development]
    C --> D[Local Tests]
    D --> E[Pull Request]
    E --> F[GitHub Actions]
    F --> G[Merge to main]
    G --> H[Close Issue]
```

Для основной ветки настроены:

- Обязательное использование Pull Request.
- Обязательная проверка Build and Test.
- Требование актуальности ветки перед слиянием.
- Запрет принудительной перезаписи истории.
- Ограничение удаления ветки.

Используются Conventional Commits с английскими типами и областями изменений и русскоязычными описаниями.

Примеры:

```text
feat(domain): реализация доменной сущности
fix(api): исправление обработки ошибок
test(infrastructure): добавление интеграционных тестов
docs: актуализация документации
```

### Управление проектом

Задачи ведутся через GitHub Issues, Milestones и GitHub Projects.

Статусы:

| Статус | Назначение |
|---|---|
| Backlog | Задача запланирована |
| Ready | Требования определены |
| In Progress | Выполняется разработка |
| Testing | Выполняются проверки |
| Done | Изменения проверены и зафиксированы |

## Целевой процесс мониторинга

```mermaid
flowchart TD
    A[BackgroundService: планировщик] --> B[Получение активных сервисов]
    B --> C[HTTP / HTTPS запрос]
    C --> D{Проверка успешна?}
    D -->|Да| E[UP]
    D -->|Нет| F[DOWN / ошибка / timeout]
    E --> G[(Сохранение результата)]
    F --> G
    G --> H[Расчёт доступности и метрик]
    H --> I[Dashboard и отчёты]
```

Monitoring Engine пока не реализован.

Предполагается сохранять время проверки, статус, HTTP-код, длительность ответа и сведения об ошибке.

Модель статусов, критерии успешности, политика повторных попыток и ограничения параллельного выполнения будут определены на этапе проектирования движка мониторинга.

## Целевая модель данных

```mermaid
erDiagram
    MONITORED_SERVICES ||--o{ CHECK_RESULTS : has
    MONITORED_SERVICES ||--o{ INCIDENTS : has

    MONITORED_SERVICES {
        uuid Id PK
        string Name
        string Description
        string Url
        int CheckIntervalSeconds
        int TimeoutSeconds
        bool IsEnabled
        datetime CreatedAt
        datetime UpdatedAt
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

Таблица monitored_services реализована. CHECK_RESULTS и INCIDENTS являются концептуальными сущностями будущих этапов.

## Roadmap

### 1.0 — VK Education

Обязательные требования брифа:

| Требование | Статус |
|---|---|
| Регистрация контролируемых сервисов | Backend реализован |
| Список сервисов | Backend реализован |
| Поиск и фильтрация | Backend реализован |
| Детальная информация о сервисе | Backend реализован |
| Периодические проверки доступности | Запланировано |
| Измерение времени ответа | Запланировано |
| Хранение результатов проверок | Запланировано |
| Отображение текущего статуса | Запланировано |
| История состояний | Запланировано |
| Метрики доступности | Запланировано |
| Отчёты | Запланировано |

Первые четыре требования реализованы на уровне серверной части. Полное выполнение будет подтверждено после реализации пользовательского интерфейса и сквозного тестирования.

### 2.0 — Professional

Дополнительные возможности:

- Уведомления через VK Messenger или MAX.
- Уведомления по email.
- Графики доступности.
- Расширенные дашборды.
- REST API для внешних интеграций.
- Дополнительные типы проверок.
- Пользователи и роли.
- Экспорт CSV/Excel.
- История инцидентов.

Базовый REST API уже реализован. Безопасный доступ внешних интеграций пока не предусмотрен.

### 3.0 — Enterprise

Перспективные интеграции:

- FTP/FTPS.
- Обмены с 1С.
- Heartbeat конвертеров и ботов.
- TCP-проверки.
- Контроль SSL-сертификатов.
- Мониторинг баз данных.
- B2B-порталы.

Проверки внешних систем должны выполняться только в рамках предоставленных полномочий.

### План спринтов

| Sprint | Направление | Статус |
|---|---|---|
| 0 | Project Setup | Завершён |
| 1 | Service Management | #17 завершена, #18 прошла CI в PR #29 |
| 2 | Monitoring Engine | Запланировано |
| 3 | Analytics | Запланировано |
| 4 | Dashboard | Запланировано |
| 5 | Testing & Release | Запланировано |
| 6 | Professional Features | Запланировано |
| 7 | Enterprise Features | Запланировано |

## Архитектурные решения

| ID | Решение | Обоснование |
|---|---|---|
| ADR-001 | .NET 10 LTS | Долгосрочная поддержка |
| ADR-002 | Clean Architecture | Изоляция бизнес-логики |
| ADR-003 | Модульный монолит | Контроль сложности |
| ADR-004 | PostgreSQL | Кроссплатформенная СУБД |
| ADR-005 | Blazor Interactive Server | Единый стек C# |
| ADR-006 | Docker Compose | Воспроизводимость окружения |
| ADR-007 | Named Volume | Независимость данных от контейнера |
| ADR-008 | Loopback binding | Ограничение сетевого доступа |
| ADR-009 | REST API | Независимость интерфейса |
| ADR-010 | xUnit | Автоматизированное тестирование |
| ADR-011 | Conventional Commits | Прозрачная история изменений |
| ADR-012 | global.json | Управление версией SDK |
| ADR-013 | EF Core и Npgsql | Типизированный доступ к PostgreSQL |
| ADR-014 | Repository Pattern | Изоляция persistence-слоя |
| ADR-015 | DTO и явный маппинг | Разделение доменной модели и API |
| ADR-016 | Testcontainers | Изолированное тестирование реальной СУБД |
| ADR-017 | DomainValidationException | Разделение бизнес-ошибок и системных исключений |
| ADR-018 | ProblemDetails | Стандартизированное представление HTTP-ошибок |
| ADR-019 | Bruno | Воспроизводимые функциональные сценарии API |
| ADR-020 | GitHub Actions | Автоматизированный контроль качества |
| ADR-021 | Protected main | Защита основной ветки |
| ADR-022 | WebApplicationFactory и среда Testing | Проверка HTTP API с реальной PostgreSQL в изолированном тестовом хосте |

Таблица представляет реестр архитектурных решений, а не отдельные утверждённые ADR-документы.

## Безопасность

### Реализованные меры

- Исключение `.env` из Git.
- Хранение локальной строки подключения через User Secrets.
- Ограничение доступа к PostgreSQL через loopback-интерфейс хоста.
- Доменная валидация входных данных.
- Ограничения целостности на уровне PostgreSQL.
- Параметризованные запросы через EF Core.
- Экранирование специальных символов поисковых шаблонов.
- Глобальная обработка исключений.
- Ограничение раскрытия внутренних ошибок API.
- Изоляция HTTP-тестов от рабочей БД с проверкой подключения перед очисткой тестовых данных.
- Защита основной ветки.
- Dependabot.
- Secret Protection и Push Protection.

### Ограничения и технический долг

- Начальная роль PostgreSQL sentinel обладает административными правами.
- Отдельная роль приложения с минимальными привилегиями не создана.
- User Secrets и `.env` не являются зашифрованными production-хранилищами.
- Требуется аудит pg_hba.conf и локальных правил авторизации PostgreSQL.
- Резервное копирование и восстановление данных не автоматизированы.
- Аутентификация и авторизация API не реализованы.
- Защита от SSRF должна быть реализована до запуска движка сетевых проверок.
- Ограничения максимального интервала и таймаута требуют уточнения.
- Rate limiting не настроен.
- Пагинация и дополнительные индексы не реализованы.
- Оптимистическая конкурентность не реализована.
- Политика хранения результатов мониторинга ещё не определена.
- CodeQL и автоматизированный анализ безопасности исходного кода не настроены.
- Production-развёртывание не подготовлено.

Текущая версия предназначена для локальной разработки и тестирования. Публикация API в открытой сети без дополнительных мер безопасности не рекомендуется.

## Инструменты разработки

Версии по отчёту об установке и последующим проверкам:

| Инструмент | Версия |
|---|---|
| Visual Studio Community 2026 | 18.13.2 |
| .NET SDK | 10.0.405 |
| Docker Desktop | 4.103.0 |
| Docker Engine | 29.10.2 |
| Docker Compose | 5.8.1 |
| WSL | 3.0.5.0 |
| DBeaver | 26.3.1 |
| Bruno | 4.4.0 |
| dotnet-ef | 10.0.16 |
| Git | 2.56.1 |

Указанные версии инструментов не являются минимальными системными требованиями.

## История изменений

См. [CHANGELOG.md](CHANGELOG.md).
