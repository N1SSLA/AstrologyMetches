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

Адрес MinIO (`Minio:Endpoint`, по умолчанию `localhost:9000`) задан в `appsettings.json`. API использует его для загрузки файлов, а ссылки на фото (presigned URL) подписываются на адрес фронтенда, по которому пришёл запрос. В Docker фото отдаёт nginx по пути `/profile-photos/`, поэтому MinIO не обязан быть доступен из браузера. Bucket `profile-photos` создаётся сам при первой загрузке.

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

## API для фронта

Полный список эндпоинтов и DTO — в Swagger: http://localhost:5198/swagger (только в Development). JSON в camelCase, даты — строки ISO 8601 в UTC (`2026-12-15T14:49:50Z`), Id — GUID строкой. Перечисления (тип уведомления, решение свайпа) — строки, а не числа.

### Авторизация

1. `POST api/users/register` или `POST api/users/login` с `{ "email", "password" }` → `{ userId, accessToken, expiresAt }`.
2. Во всех остальных запросах — заголовок `Authorization: Bearer <accessToken>`.
3. Токен живёт 60 минут (`Jwt:LifetimeMinutes`), refresh-токена нет. Ответ `401` значит, что токена нет или он истёк: нужно войти заново.
4. В SignalR токен передаётся не заголовком, а в query `access_token` (только для `/hubs/...`). Клиент `@microsoft/signalr` делает это сам, если задать `accessTokenFactory`.

### Ошибки

Все ошибки приходят в формате `ProblemDetails` (`Content-Type: application/problem+json`):

```json
{ "title": "Не найдено", "status": 404, "detail": "Профиль не найден. Заполните профиль.", "instance": "/api/profiles/me" }
```

- `detail` — текст для пользователя, его можно показывать как есть.
- `400` при неверных полях запроса (DataAnnotations) приходит как `ValidationProblemDetails`: вместо `detail` — `errors` по полям, например `{ "errors": { "Email": ["The Email field is required."] } }`. Если у атрибута в DTO не задан `ErrorMessage`, текст стандартный, на английском — для пользователя его лучше заменить своим по имени поля.
- Коды: `400` — неверные данные, `401` — нет или истёк токен, `403` — нет доступа (чужой чат), `404` — не найдено (в том числе чужое уведомление), `409` — конфликт (email занят), `500` — ошибка сервера, `detail` у неё общий, без подробностей.

### Анкета

`GET/PUT api/profiles/me` отдаёт и сохраняет `name`, `bio` (до 500 символов), `gender` (до 30), `interests` (до 300, строка через запятую) и `lookingFor` (до 100), а также данные рождения. Поля анкеты необязательны: пустая строка означает, что пользователь их не заполнил. Часовой пояс можно подставить по городу через `GET api/astrology/city-info?city=...`.

### Фото

- Загрузка — `POST api/profiles/me/photos`, `multipart/form-data`, поле `file`. Форматы JPEG, PNG, WebP, до 5 МБ, не больше 6 фото.
- В ответах фото есть поле `url` — временная ссылка в MinIO, живёт 60 минут. Когда картинка перестала грузиться, запросите список фото заново (`GET api/profiles/me/photos` или `GET api/profiles/{profileId}/photos`).

### Мэтчи

`GET api/matching/matches` — активные мэтчи. `matchPercent` и `scoreDescription` — совместимость, посчитанная в момент мэтча; если её ещё не считали, `matchPercent` = `null`, а `scoreDescription` пустой. Свежая совместимость пары — `GET api/astrology/compatibility/{userId}` (пересчитывает через AstroService).

### Чат

REST (`api/chat`), ключ чата — `matchId` (он есть сразу после мэтча, сам чат создаётся с первым сообщением):

| Запрос | Ответ |
|---|---|
| `GET api/chat/chats` | список `ChatListItemDto`: собеседник (`partnerUserId`, `partnerProfileId`, имя, фото), `compatibilityPercent` (null, если ещё не считали), последнее сообщение, `unreadCount`, `lastActivityAt`; свежие сверху |
| `GET api/chat/chats/{matchId}/messages?before=&limit=50` | страница `MessageDto` по возрастанию времени; следующая (более старая) страница — с `before` = `sentAt` первого сообщения |
| `POST api/chat/chats/{matchId}/read` | `204`, сообщения собеседника отмечены прочитанными |

SignalR: хаб `/hubs/chat`.

| Вызов клиента | Что делает |
|---|---|
| `JoinChatAsync(matchId)` | войти в чат при открытии экрана, чтобы получать новые сообщения |
| `LeaveChatAsync(matchId)` | выйти из чата при закрытии экрана |
| `SendMessageAsync(matchId, body)` | сохранить сообщение (до 2000 символов) и разослать участникам |
| `CloseChatAsync(matchId)` | вызвать после успешного размэтча, чтобы собеседник получил `ChatClosed`; для активного мэтча — ошибка |

| Событие сервера | Данные |
|---|---|
| `MessageReceived` | `MessageDto` (`id`, `chatId`, `senderId`, `body`, `sentAt`, `readAt`) |
| `ChatClosed` | `{ matchId }` — мэтч разорван, чат нужно закрыть |

- Ошибка вызова (нет доступа, пустое сообщение) приходит как ошибка `invoke` с текстом вида `… HubException: Сообщение не может быть пустым.` Показывать пользователю стоит часть после `HubException: `.
- После переподключения (`withAutomaticReconnect` → `onreconnected`) снова вызовите `JoinChatAsync`: группы чата при обрыве теряются.
- Размэтч: `POST api/matching/matches/{matchId}/unmatch` → `204` (повторно — `400`, чужой мэтч — `404`). Затем тот же клиент вызывает в хабе `CloseChatAsync(matchId)`, и все, кто сейчас в этом чате, получают `ChatClosed`.
- После размэтча чат пропадает из списка у обоих, писать и читать его нельзя (`403` / ошибка хаба), пара больше не появляется в ленте и не сматчится снова.

### Уведомления

REST (`api/notifications`):

| Запрос | Ответ |
|---|---|
| `GET api/notifications?page=1&pageSize=20` | `{ items: NotificationDto[], totalCount, page, pageSize }`, новые сверху; `pageSize` до 50 |
| `GET api/notifications/unread-count` | `{ count }` |
| `POST api/notifications/{id}/read` | `204`; чужое или несуществующее — `404` |
| `POST api/notifications/read-all` | `204` |

`NotificationDto`: `id`, `type` (`NewMatch`, `NewMessage`, `DateRecommendation`), `title`, `body`, `actorId`, `matchId`, `createdAt`, `isRead`.

SignalR: хаб `/hubs/notifications`, методов нет, клиент только слушает.

| Событие сервера | Данные |
|---|---|
| `NotificationReceived` | `NotificationDto` |

- Событие приходит во все открытые вкладки получателя сразу после сохранения уведомления. Если пользователь не в сети, уведомление всё равно есть в `GET api/notifications`.
- Пока у пользователя есть непрочитанное уведомление о сообщениях в чате, новые по этому чату не создаются: одно уведомление на пачку сообщений.
- После переподключения запросите заново `GET api/notifications/unread-count`, чтобы не потерять уведомления за время обрыва.

### CORS

В Development API разрешает запросы с любого адреса (`AllowAnyOrigin`), но без cookies. SignalR в браузере по умолчанию шлёт запросы с `withCredentials`, и браузер такой ответ отклонит, поэтому при создании подключения укажите `withCredentials: false`:

```ts
new HubConnectionBuilder()
  .withUrl(`${apiUrl}/hubs/chat`, { accessTokenFactory: () => token, withCredentials: false })
  .withAutomaticReconnect()
  .build();
```
