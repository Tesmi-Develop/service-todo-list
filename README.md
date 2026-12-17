# Notes & Reminders Service API

HTTP API для регистрации пользователей, управления их категориями и заметками, а также для создания напоминаний к заметкам и изменения их статуса.

## 1. Архитектура

- **ASP.NET Core и C# (.NET 10)**. Контроллеры принимают HTTP-запросы и передают их сервисам в [`service_TODO_list/Services`](service_TODO_list/Services). DTO, валидация и настройка сериализации определяют JSON-контракт.
- **PostgreSQL 17 и EF Core через Npgsql**. Сервисы читают и сохраняют данные через [`AppDbContext`](service_TODO_list/Data/AppDbContext.cs).

## 2. Быстрый старт с Docker Compose

Понадобятся Git, запущенный Docker и команда `docker compose`. Команды ниже рассчитаны на Bash. Для сборки API Compose использует [`service_TODO_list/Dockerfile`](service_TODO_list/Dockerfile), который восстанавливает зависимости, собирает и публикует приложение в образах .NET 10. Для этого варианта локальный .NET SDK не нужен.

### Шаг 1. Получить код

```bash
git clone --branch dev --single-branch https://github.com/Tesmi-Develop/service-todo-list.git
cd service-todo-list
```

### Шаг 2. Собрать и запустить сервисы

```bash
docker compose up -d --build
docker compose ps
```

Для штатного запуска все переменные уже заданы в `compose.yaml`. Блок окружения API выглядит так.

```yaml
environment:
  ASPNETCORE_ENVIRONMENT: Development
  ASPNETCORE_URLS: http://+:8080
  ConnectionStrings__DefaultConnection: "Host=postgres;Port=5432;Database=todo_db;Username=todo_user"
  Kafka__BootstrapServers: "kafka:29092"
  Kafka__Topic: "todo.events"
  Kafka__DlqTopic: "todo.events.dlq"
  Kafka__GroupId: "todo-service-group"
```

### Шаг 3. Проверить запуск

```bash
curl --fail-with-body --include http://localhost:5000/health
```

```json
{"status":"UP"}
```

### Запуск API на хосте

Если нужен запуск под отладчиком, поднимите только зависимости. Из корня репозитория с .NET SDK 10 выполните следующие команды. Перед переключением с полного запуска остановите сервисы через `docker compose down`, чтобы освободить порт `5000`.

```bash
docker compose up -d --wait postgres kafka
dotnet run --project service_TODO_list/service_TODO_list.csproj --launch-profile http
```

Профиль [`http`](service_TODO_list/Properties/launchSettings.json) уже задаёт `Development`, адрес API `http://localhost:5000`, PostgreSQL на `localhost:5433` и Kafka на `127.0.0.1:9092`. Проверьте `/health` из второго терминала.

### Остановка

```bash
docker compose down
```

Данные сохраняются в именованных томах `postgres_data` и `kafka_data`. При запуске API на хосте завершите `dotnet run` через Ctrl+C.

## 3. PostgreSQL и миграции

Все четыре таблицы имеют первичный ключ `Id` типа `bigint`. Названия столбцов ниже приведены в регистре, используемом в миграциях.

| Таблица | Столбцы помимо `Id` | Связи и ограничения |
| --- | --- | --- |
| `Users` | `Username` (до 50 символов), `Email` (до 100), `CreatedAt` | Уникальный индекс `IX_Users_Email`. |
| `Categories` | `UserId`, `Name` (до 50 символов) | `UserId` ссылается на `Users.Id`. Удаление пользователя каскадно удаляет его категории. |
| `Notes` | `UserId`, `CategoryId`, `Title` (до 200 символов), `Content` (до 3000), `IsPinned`, `CreatedAt`, `UpdatedAt` | Удаление пользователя каскадно удаляет его заметки. При удалении категории `CategoryId` становится `NULL`. |
| `Reminders` | `NoteId`, `RemindAt`, `Status` (текст), `CreatedAt` | `NoteId` ссылается на `Notes.Id`. Удаление заметки каскадно удаляет её напоминания. |

## 4. API-контракт

| Метод и путь | Назначение | Успешный ответ |
| --- | --- | --- |
| `GET /health` | Проверить состояние API | `200`, `{"status":"UP"}` |
| `POST /users` | Зарегистрировать пользователя по `username` и `email` | `201`, пользователь |
| `GET /users/{id}` | Получить пользователя | `200`, пользователь |
| `GET /categories` | Получить список категорий с фильтрами `userId`, `q` | `200`, страница категорий |
| `POST /categories` | Создать категорию по `userId` и `name` | `201`, категория |
| `GET /categories/{id}` | Получить категорию | `200`, категория |
| `PUT /categories/{id}` | Изменить `name` категории | `200`, категория |
| `DELETE /categories/{id}` | Удалить категорию | `204` |
| `GET /notes` | Получить список заметок с фильтрами `userId`, `categoryId`, `q`, `isPinned` | `200`, страница заметок |
| `POST /notes` | Создать заметку для `userId` с `title`, `content`, необязательными `categoryId` и `isPinned` | `201`, заметка |
| `GET /notes/{id}` | Получить заметку | `200`, заметка |
| `PUT /notes/{id}` | Заменить редактируемые поля `categoryId`, `title`, `content`, `isPinned` | `200`, заметка |
| `PATCH /notes/{id}` | Обновить заданные поля заметки | `200`, заметка |
| `DELETE /notes/{id}` | Удалить заметку | `204` |
| `GET /notes/{id}/reminders` | Получить напоминания заметки с необязательным фильтром `status` | `200`, страница напоминаний |
| `POST /notes/{id}/reminders` | Создать напоминание с полем `remindAt` | `201`, напоминание в статусе `PENDING` |
| `GET /reminders/{id}` | Получить напоминание | `200`, напоминание |
| `DELETE /reminders/{id}` | Удалить напоминание | `204` |
| `PATCH /reminders/{id}/status` | Изменить поле `status` | `200`, напоминание |

### Тела запросов и ответов

- Запросы с телом отправляйте с `Content-Type: application/json`. Имена полей чувствительны к регистру. API отклоняет неизвестные поля, комментарии и завершающие запятые в JSON.
- Страница списка содержит `items`, `page`, `size` и `total`. Нумерация страниц начинается с `0`. По умолчанию `page=0` и `size=20`, допустимый размер страницы — от `1` до `100`.
- Для категорий и заметок сортировка задаётся как `sort=поле,asc` или `sort=поле,desc`. По умолчанию используется `id,asc`. Поддерживаемые поля категорий — `id`, `name`, `userId`. Для заметок доступны `id`, `categoryId`, `userId`, `isPinned`, `title`. Напоминания сортируются по возрастанию `id`.
- Фильтр `q` ищет подстроку без учёта регистра. Для категорий поиск идёт по названию, для заметок — по заголовку и содержимому.
- При `PATCH /notes/{id}` пропущенные поля и поля со значением `null` сохраняют прежние значения. Чтобы отвязать заметку от категории, отправьте `PUT /notes/{id}` с `categoryId: null` и остальными редактируемыми полями.
- Для `remindAt` используйте дату и время в UTC, например формат с суффиксом `Z`. В JSON статус напоминания имеет значения `PENDING`, `SENT`, `COMPLETED`, `CANCELLED`.

### Ошибки

Прикладные ошибки используют [`ApiErrorResponse`](service_TODO_list/Contracts/Responses/ApiErrorResponse.cs) с полями `status`, `error`, `message` и необязательным `fields`. В `fields` имя поля отображается в массив сообщений. Например, запрос списка заметок с `size=0` возвращает `400`.

```json
{
  "status": 400,
  "error": "Bad Request",
  "message": "Check request fields",
  "fields": {
    "size": ["invalid size value"]
  }
}
```

| Код | Когда встречается |
| --- | --- |
| `400 Bad Request` | Некорректный JSON, ошибка валидации тела или недопустимые параметры списка. |
| `404 Not Found` | Запрошенная запись отсутствует. Например, создание напоминания для отсутствующей заметки возвращает `404`. |
| `409 Conflict` | Например, email уже зарегистрирован или нарушена проверка дубликата имени категории. |
| `415 Unsupported Media Type` | ASP.NET Core не может обработать тип содержимого запроса с телом. Формат ответа может отличаться от `ApiErrorResponse`. |
| `500 Internal Server Error` | Необработанное исключение в HTTP-конвейере. |
| `503 Service Unavailable` | Контроллер `/health` возвращает этот код, если отчёт `HealthCheckService` не имеет статуса `Healthy`. |
