# AstrologyMatches — backend

ASP.NET Core Web API (.NET 10), модульный монолит. Правила и архитектура — в корневом `AGENTS.md`.

## Что нужно

- .NET SDK 10
- Docker (для PostgreSQL и MinIO)

## Запуск всего проекта через Docker Compose

Из корня репозитория:

```
cp .env.example .env
# отредактируйте .env и задайте JWT_KEY (не короче 32 символов)
docker compose up --build
```

- Фронтенд: http://localhost:8080
- Swagger: http://localhost:8080/swagger (при `ASPNETCORE_ENVIRONMENT=Development`)
- Health: http://localhost:8080/health
- MinIO console: http://localhost:9001

Compose сам поднимает PostgreSQL, MinIO и AstroService, применяет миграции отдельным сервисом `migrate` и запускает API. Остановить: `docker compose down`. Удалить данные: `docker compose down -v`.

Туннель Cloudflare локально не запускается. При необходимости: `docker compose --profile tunnel up`.

## Локальные PostgreSQL и MinIO без Compose

Если нужны только PostgreSQL и MinIO, их можно поднять вручную. Пароли ниже подходят только для локальной разработки.

Используемые Docker-образы (версии проверены 2026-11-16):

| Сервис | Образ | Контейнер | Порты | Версия внутри |
|---|---|---|---|---|
| PostgreSQL | `postgres:17.11` (Docker Hub) | `astro-db` | 5432 | PostgreSQL 17.11 |
| MinIO | `pgsty/minio:latest` | `astro-minio` | 9000 (S3 API), 9001 (консоль) | образ из compose |

PostgreSQL закреплён по минорной версии `17.11`, чтобы у команды была одинаковая БД. MinIO временно используем из `pgsty/minio:latest`: версионных тегов у этого образа нет.

```
docker run -d --name astro-db -p 5432:5432 -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=astrology_matches postgres:17.11
docker run -d --name astro-minio --user root -p 9000:9000 -p 9001:9001 -v astro-minio-data:/data -e MINIO_ROOT_USER=minioadmin -e MINIO_ROOT_PASSWORD=minioadmin pgsty/minio:latest server /data --console-address ":9001"
```

Консоль MinIO: http://localhost:9001.

Про образ MinIO:
- Официальные образы больше не скачиваются: `minio/minio` удалён с Docker Hub, а `quay.io/minio/minio` требует авторизации. Поэтому временно используем `pgsty/minio` с тегом `latest`.
- Внутри неё MinIO работает не от root и не может писать в том. Для локальной разработки запускаем с `--user root`.
- Файлы лежат в томе `astro-minio-data` и не пропадают при пересоздании контейнера.

Если MinIO отвечает 403 с `RequestTimeTooSkewed`, значит часы Docker разошлись с часами Windows (так бывает после сна компьютера). Перезапустите Docker Desktop.

## Секреты

Секреты не коммитим, задаём через user-secrets (из корня репозитория):

```
dotnet user-secrets set "Jwt:Key" "<случайная строка не короче 32 символов>" --project backend/dotnet/Host/AstrologyMatches.Api
dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Port=5432;Database=astrology_matches;Username=postgres;Password=postgres" --project backend/dotnet/Host/AstrologyMatches.Api
dotnet user-secrets set "Minio:AccessKey" "minioadmin" --project backend/dotnet/Host/AstrologyMatches.Api
dotnet user-secrets set "Minio:SecretKey" "minioadmin" --project backend/dotnet/Host/AstrologyMatches.Api
```

Без `Jwt:Key`, `ConnectionStrings:Database` или ключей MinIO приложение не запустится и напишет, чего не хватает.

Адрес MinIO (`Minio:Endpoint`, по умолчанию `localhost:9000`) задан в `appsettings.json`. По этому же адресу браузер открывает ссылки на фото (presigned URL), поэтому MinIO должен быть доступен и из браузера. Bucket `profile-photos` создаётся сам при первой загрузке.

Необязательно: `AutoMapper:LicenseKey` — ключ бесплатной Community-лицензии AutoMapper. Без него AutoMapper работает и только пишет в лог предупреждение (для разработки это допустимо).

## Миграции БД

`dotnet-ef` подключён как локальный инструмент (`dotnet-tools.json` в корне репозитория). Один раз после клонирования:

```
dotnet tool restore
```

Применить миграции модуля (из корня репозитория, для каждого модуля своя команда):

```
dotnet ef database update --context UsersDbContext --project backend/dotnet/Modules/Users/AstrologyMatches.Users.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api
dotnet ef database update --context ProfilesDbContext --project backend/dotnet/Modules/Profiles/AstrologyMatches.Profiles.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api
dotnet ef database update --context AstrologyDbContext --project backend/dotnet/Modules/Astrology/AstrologyMatches.Astrology.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api
dotnet ef database update --context MatchingDbContext --project backend/dotnet/Modules/Matching/AstrologyMatches.Matching.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api
dotnet ef database update --context NotificationsDbContext --project backend/dotnet/Modules/Notifications/AstrologyMatches.Notifications.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api
dotnet ef database update --context ChatDbContext --project backend/dotnet/Modules/Chat/AstrologyMatches.Chat.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api
```

Новая миграция:

```
dotnet ef migrations add <Имя> --context UsersDbContext --project backend/dotnet/Modules/Users/AstrologyMatches.Users.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api --output-dir Persistence/Migrations
```

## Запуск

```
dotnet build backend/dotnet
dotnet test backend/dotnet
dotnet run --project backend/dotnet/Host/AstrologyMatches.Api --launch-profile http
```

- Swagger UI: http://localhost:5198/swagger (только в Development)
- Проверка, что сервис жив: http://localhost:5198/health

## Структура

```
Directory.Build.props            общие настройки проектов
Host/AstrologyMatches.Api        Program.cs, middleware, Swagger, JWT
Shared/AstrologyMatches.Shared   общие исключения, настройки JWT, GetUserId()
Modules/Users/...                регистрация, вход, аккаунт (api/users)
Modules/Profiles/...             анкета, данные рождения и фото (api/profiles/me, api/profiles/.../photos)
Modules/Astrology/...            натальная карта и совместимость через AstroService (api/astrology/...)
Modules/Matching/...             лента кандидатов, свайпы и мэтчи (api/matching/...)
Modules/Chat/...                 чаты по мэтчам: список и история (api/chat/...), сообщения через SignalR (/hubs/chat)
Modules/Notifications/...        уведомления: список, счётчик, прочтение (api/notifications), события через SignalR (/hubs/notifications)
tests/AstrologyMatches.<Модуль>.Tests
```

AstroService запускается отдельно (по умолчанию `http://127.0.0.1:8000`), его адрес задаётся в `AstroService:BaseUrl` (`appsettings.json`). В Docker Compose адрес `http://astro:8000` и AstroService поднимается автоматически.

## Чат (SignalR) для фронта

Хаб: `/hubs/chat`, только с JWT. WebSocket не передаёт заголовок `Authorization`, поэтому токен передаётся в query: клиент `@microsoft/signalr` делает это сам, если задать `accessTokenFactory`.

| Вызов клиента | Что делает |
|---|---|
| `JoinChatAsync(matchId)` | войти в чат мэтча при открытии экрана, чтобы получать новые сообщения |
| `LeaveChatAsync(matchId)` | выйти из чата при закрытии экрана |
| `SendMessageAsync(matchId, body)` | сохранить сообщение и разослать участникам |

| Событие сервера | Данные |
|---|---|
| `MessageReceived` | `MessageDto` (`id`, `chatId`, `senderId`, `body`, `sentAt`, `readAt`) |

Ошибки (нет доступа к чату, пустое сообщение) приходят клиенту как ошибка вызова с понятным текстом. После переподключения (`onreconnected`) клиент снова вызывает `JoinChatAsync`.

REST (`api/chat`): `GET chats` — список чатов, `GET chats/{matchId}/messages?before=&limit=50` — история, `POST chats/{matchId}/read` — отметить прочитанным.

## Уведомления (SignalR) для фронта

Хаб: `/hubs/notifications`, только с JWT (токен так же, через `accessTokenFactory`). Методов у хаба нет: клиент подключается и слушает.

| Событие сервера | Данные |
|---|---|
| `NotificationReceived` | `NotificationDto` (`id`, `type`, `title`, `body`, `actorId`, `matchId`, `createdAt`, `isRead`) |

Событие приходит всем открытым вкладкам получателя сразу после сохранения уведомления. Если пользователь не в сети, уведомление всё равно есть в `GET api/notifications`. Чтобы не потерять уведомления за время обрыва, после переподключения (`onreconnected`) запросите заново `GET api/notifications/unread-count`.
