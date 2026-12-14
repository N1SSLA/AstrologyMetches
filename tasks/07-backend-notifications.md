# Бэкенд: Notifications

Новый модуль `backend/dotnet/Modules/Notifications`, схема БД `notifications`, контекст `NotificationsDbContext`.
Модуль ни от кого не зависит: Matching и Chat сами вызывают `INotificationsModuleApi`. Начинать можно уже сейчас.

Таблица по схеме БД: `notifications (id, recipient_id, actor_id, match_id, type, title, body, payload, created_at, read_at, push_sent_at)`. `recipient_id` и `actor_id` — userId.

---

### NOTIF-1. Каркас модуля и Contracts

**Исполнитель:** Даня
**Зависит от:** —

**Описание задания:**
1. Создать модуль по [инструкции](guide-backend.md#1-новый-модуль-на-примере-matching). Ссылок на другие модули нет.
2. **Domain:**
   - enum `NotificationType { NewMatch, NewMessage, DateRecommendation }`;
   - `Notification`: `Id`, `RecipientId`, `ActorId` (Guid?), `MatchId` (Guid?), `Type`, `Title`, `Body`, `Payload` (string? — JSON с доп. данными для фронта, например `{"matchId":"…"}`), `CreatedAt`, `ReadAt` (DateTime?), `PushSentAt` (DateTime?);
   - `bool IsRead => ReadAt != null;`
   - `void MarkAsRead(DateTime now)` — ставит `ReadAt`, только если ещё не прочитано.
3. **Конфигурация:** `title` до 100, `body` до 500, `payload` — `jsonb` (`HasColumnType("jsonb")`), enum строкой, индекс `(recipient_id, created_at)` для списка и `(recipient_id, read_at)` для счётчика.
4. Миграция `InitialNotifications`.
5. **Contracts** `Application/Contracts/INotificationsModuleApi.cs`:
   ```csharp
   public interface INotificationsModuleApi
   {
       Task CreateAsync(CreateNotificationRequest request, CancellationToken ct);
   }

   public record CreateNotificationRequest(Guid RecipientId, NotificationKind Kind, string Title, string Body,
       Guid? ActorId = null, Guid? MatchId = null, bool SkipIfUnreadExists = false);

   public enum NotificationKind { NewMatch, NewMessage, DateRecommendation }
   ```
   - `NotificationKind` — копия enum для контракта, чтобы другие модули не ссылались на Domain Notifications.
   - `SkipIfUnreadExists = true` — не создавать уведомление, если у получателя уже есть непрочитанное того же типа по тому же `MatchId` (нужно Chat, чтобы не слать уведомление на каждое сообщение).
6. Реализация `Infrastructure/Contracts/NotificationsModuleApi.cs` (сохраняет `Notification`), регистрация в `AddNotificationsModule`.
7. Отправить сигнатуру авторам Matching и Chat (в чат команды, ссылкой на файл в PR).

**Тесты** (`NotificationsModuleApiTests.cs`):
- `CreateAsync_ValidRequest_SavesNotification`;
- `CreateAsync_SkipIfUnreadExistsAndUnreadExists_DoesNotCreate`;
- `CreateAsync_SkipIfUnreadExistsButAllRead_Creates`.

**Критерий готовности:**
- [ ] модуль подключён, миграция применяется на чистую БД;
- [ ] авторы Matching и Chat знают сигнатуру и подтвердили её;
- [ ] тесты выше проходят.

---

### NOTIF-2. Список и прочтение

**Исполнитель:** Даня
**Зависит от:** NOTIF-1

**Описание задания:**
Нужен для экрана уведомлений из user story «Push-уведомления…» (список с датой и отметкой «прочитано / new»).

1. **DTO:**
   ```csharp
   public record NotificationDto(Guid Id, NotificationKind Type, string Title, string Body,
       Guid? ActorId, Guid? MatchId, DateTime CreatedAt, bool IsRead);

   public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
   public record UnreadCountDto(int Count);
   ```
   `PagedResult<T>` может пригодиться другим модулям — если так, перенести в Shared (согласовать).
2. **Сервис** `INotificationService`:
   - `GetMyAsync(Guid userId, int page, int pageSize, ct)` — `page ≥ 1`, `pageSize` 1…50 (по умолчанию 20); новые сверху;
   - `GetUnreadCountAsync(Guid userId, ct)`;
   - `MarkAsReadAsync(Guid userId, Guid notificationId, ct)` — ищем по `Id` **и** `RecipientId == userId`; не нашли → `NotFoundException` (не говорим, что чужое уведомление существует);
   - `MarkAllAsReadAsync(Guid userId, ct)`.
3. **Контроллер** `Controllers/NotificationsController.cs`, `[Route("api/notifications")]`, `[Authorize]`:
   - `GET api/notifications?page=1&pageSize=20` → `200 PagedResult<NotificationDto>`;
   - `GET api/notifications/unread-count` → `200 UnreadCountDto`;
   - `POST api/notifications/{id:guid}/read` → `204`, 404;
   - `POST api/notifications/read-all` → `204`.
4. Временно для проверки до готовности Matching можно создать уведомление вручную в БД (SQL `INSERT`) — эндпоинт «создать уведомление» наружу **не** делаем.

**Тесты** (`NotificationServiceTests.cs`):
- `GetMyAsync_ReturnsOnlyOwnNewestFirst`;
- `GetMyAsync_SecondPage_ReturnsRemainingItems`;
- `MarkAsReadAsync_ForeignNotification_ThrowsNotFoundException`;
- `MarkAsReadAsync_Twice_KeepsFirstReadAt`;
- `GetUnreadCountAsync_AfterMarkAllAsRead_ReturnsZero`.

**Критерий готовности:**
- [ ] в Swagger: список, счётчик, прочтение одного и всех работают;
- [ ] чужое уведомление прочитать нельзя (404);
- [ ] тесты выше проходят.

---

### NOTIF-3. Уведомления в реальном времени

**Исполнитель:** Даня
**Зависит от:** NOTIF-2, COM-2

**Описание задания:**
Чтобы счётчик в шапке обновлялся без перезагрузки страницы.

1. Хаб `Infrastructure/Hubs/NotificationsHub.cs` (`[Authorize]`, без методов: клиент только слушает) на `/hubs/notifications`. Отдельный хаб, а не общий с чатом: модули не должны зависеть друг от друга. Записать решение в `notes/architecture.md`.
2. SignalR сам связывает подключение с пользователем через `IUserIdProvider`. По умолчанию он берёт claim `ClaimTypes.NameIdentifier`, а у нас `sub`, поэтому нужен свой класс:
   ```csharp
   public class SubClaimUserIdProvider : IUserIdProvider
   {
       public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst("sub")?.Value;
   }
   ```
   Положить в Host (он общий для всех хабов) и зарегистрировать `services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();`. Это пригодится и ChatHub.
3. В `NotificationsModuleApi.CreateAsync` после сохранения: `await _hubContext.Clients.User(request.RecipientId.ToString()).SendAsync("NotificationReceived", dto, ct);` (`IHubContext<NotificationsHub>` через конструктор).
4. `app.MapHub<NotificationsHub>("/hubs/notifications");` в `Program.cs`.
5. Имя хаба и события записать в `backend/dotnet/README.md` для фронта.

**Тесты:**
- `CreateAsync_Saved_SendsNotificationReceivedToRecipient` — мок `IHubContext<NotificationsHub>` (`Mock<IHubClients>`, `Mock<IClientProxy>`, проверить `SendCoreAsync("NotificationReceived", ...)`).

**Критерий готовности:**
- [ ] вручную: при взаимном лайке второй пользователь получает событие без перезагрузки (видно в консоли браузера или на тестовой странице);
- [ ] тест выше проходит.

---

### NOTIF-4. Push-уведомления и рекомендации дней

**Исполнитель:** Даня
**Зависит от:** DEC-5 (и ASVC-5, если выбран расчёт в AstroService)

**Описание задания:**
Закрывает user story «Push-уведомления с рекомендациями по дням». Объём зависит от решения DEC-5; ниже — части, которые нужны при любом варианте, и часть для Web Push.

**А. Рекомендации дней (при любом способе доставки)**
1. Notifications ни от кого не зависит, поэтому рекомендации генерирует не он, а модуль, у которого есть мэтчи и астрология. Предложение: `DateRecommendationJob : BackgroundService` в **Matching.Infrastructure** — Matching уже знает мэтчи и зависит от Astrology и Notifications. Согласовать с автором Matching.
2. Раз в сутки (например, в 09:00 UTC; проверка через `PeriodicTimer` раз в час и сравнение с датой последнего запуска):
   - пройти по активным мэтчам пачками по 100;
   - для пары получить рекомендацию (из AstroService через новый метод `IAstrologyModuleApi.GetDateRecommendationAsync` или по правилу из DEC-5);
   - если есть хороший день в ближайшие 7 дней — `CreateAsync` обоим с `Kind = DateRecommendation`, `SkipIfUnreadExists = true`.
3. `BackgroundService` — singleton, поэтому сервисы со `Scoped` брать через `IServiceScopeFactory.CreateScope()` внутри цикла.

**Б. Web Push (только если выбран в DEC-5)**
1. Пакет для отправки (например, `WebPush` на NuGet) — сначала объяснение команде.
2. VAPID-ключи: сгенерировать один раз, публичный — в `appsettings.json`, приватный — в user-secrets / переменных окружения.
3. Таблица `push_subscriptions (id, user_id, endpoint, p256dh, auth, created_at)`, миграция.
4. Эндпоинты: `GET api/notifications/push/public-key`, `POST api/notifications/push/subscriptions`, `DELETE api/notifications/push/subscriptions`.
5. В `CreateAsync` после сохранения — отправить push на все подписки получателя, проставить `push_sent_at`; подписку, на которую пришёл ответ 404/410, удалить.

**Тесты:**
- `DateRecommendationJob_RunsOncePerDay`;
- `DateRecommendationJob_UnmatchedPair_Skipped`;
- для Web Push — `CreateAsync_ExpiredSubscription_Removed` (мок отправителя).

**Критерий готовности:**
- [ ] паре с активным мэтчем приходит рекомендация выбранным в DEC-5 способом;
- [ ] одной паре не больше одной рекомендации в день, после размэтча рекомендации прекращаются;
- [ ] секретный VAPID-ключ (если есть) не в репозитории;
- [ ] тесты выше проходят.
