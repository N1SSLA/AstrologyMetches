# Бэкенд: Chat (SignalR)

Новый модуль `backend/dotnet/Modules/Chat`, схема БД `chat`, контекст `ChatDbContext`.
Правила из `AGENTS.md`:
- хаб `ChatHub` лежит в `Chat.Infrastructure` и тонкий: вызывает `ChatService`, тот сохраняет сообщение в БД, и только после этого хаб рассылает его;
- хаб только для авторизованных, JWT приходит в query-параметре `access_token`;
- перед отправкой проверяем, что пользователь — участник чата и мэтч активен;
- история переписки — обычным REST-запросом, не через хаб.

Таблицы по схеме БД: `chats (id, match_id, created_at)`, `messages (id, chat_id, sender_id, body, sent_at, read_at)`. `sender_id` — это userId.

Задачи ниже написаны для варианта 1 из DEC-3 («чат создаётся лениво»). Если команда выберет другой вариант, поправить CHAT-1 и CHAT-3.

---

### CHAT-1. Каркас модуля, чаты и сообщения в БД

**Исполнитель:** Даня
**Зависит от:** DEC-3, MATCH-6

**Описание задания:**
1. Создать модуль по [инструкции](guide-backend.md#1-новый-модуль-на-примере-matching). `Chat.Application` ссылается на `Matching.Application`, `Profiles.Application`, `Astrology.Application`, `Notifications.Application` (только `Contracts/`).
2. **Domain:**
   - `Chat`: `Id`, `MatchId`, `CreatedAt`. Конструктор `Chat(Guid matchId, DateTime now)`;
   - `Message`: `Id`, `ChatId`, `SenderId`, `Body`, `SentAt`, `ReadAt` (DateTime?); `public const int MaxBodyLength = 2000;`
     - конструктор обрезает пробелы по краям; пустое → `ValidationException("Сообщение не может быть пустым.")`; длиннее 2000 → `ValidationException`;
     - `void MarkAsRead(DateTime now)` — ставит `ReadAt`, только если он ещё `null`.
3. **Конфигурации:**
   - `chats`: уникальный индекс `match_id` (один чат на мэтч);
   - `messages`: FK `chat_id → chats.id` (одна схема) с каскадным удалением, `body` `HasMaxLength(2000)`, индекс `(chat_id, sent_at)` для истории.
4. Миграция `InitialChat`.

**Тесты** (`MessageTests.cs`):
- `Constructor_WhitespaceBody_ThrowsValidationException`;
- `Constructor_TooLongBody_ThrowsValidationException`;
- `MarkAsRead_AlreadyRead_KeepsFirstReadAt`.

**Критерий готовности:**
- [ ] модуль подключён в `Program.cs`, миграция применяется на чистую БД;
- [ ] тесты выше проходят.

---

### CHAT-2. ChatHub: отправка сообщений в реальном времени

**Исполнитель:** Даня
**Зависит от:** CHAT-1, COM-2, NOTIF-1

**Описание задания:**
Закрывает user stories «Писать мэтчу» и «Общаться в чате».

1. **DTO:** `record MessageDto(Guid Id, Guid ChatId, Guid SenderId, string Body, DateTime SentAt, DateTime? ReadAt)`.
2. **Сервис** `IChatService` / `ChatService`:
   - `Task<Chat> GetOrCreateChatAsync(Guid userId, Guid matchId, ct)`:
     1. `await _matching.IsActiveMatchParticipantAsync(matchId, userId)` → `false` → `ForbiddenException("Нет доступа к этому чату.")`;
     2. найти чат по `match_id`; нет — создать. Гонку двух одновременных созданий ловить по уникальному индексу и перечитать.
   - `Task<MessageDto> SendMessageAsync(Guid userId, Guid matchId, string body, ct)`:
     1. `GetOrCreateChatAsync` (внутри — проверка участника и активного мэтча);
     2. `new Message(...)`, сохранить;
     3. уведомление получателю через `INotificationsModuleApi.CreateAsync` с типом `NewMessage`, `title` = «Новое сообщение», `body` = первые 100 символов текста. Чтобы не завалить уведомлениями, передать `SkipIfUnreadExists = true` (NOTIF-1): тогда новое не создастся, пока у получателя есть непрочитанное `NewMessage` по этому мэтчу;
     4. вернуть `MessageDto`.
   Почему ключ — `matchId`, а не `chatId`: фронт знает мэтч сразу после свайпа, а чат при ленивом создании может ещё не существовать.
3. **Хаб** `Infrastructure/Hubs/ChatHub.cs`:
   ```csharp
   [Authorize]
   public class ChatHub : Hub
   {
       // клиент вызывает при открытии экрана чата
       public async Task JoinChatAsync(Guid matchId)
       // клиент вызывает при отправке
       public async Task SendMessageAsync(Guid matchId, string body)
   }
   ```
   - `userId` — `Context.User!.GetUserId()`;
   - `JoinChatAsync`: проверить доступ через `GetOrCreateChatAsync`, затем `Groups.AddToGroupAsync(Context.ConnectionId, $"match-{matchId}")`;
   - `SendMessageAsync`: `MessageDto message = await _chatService.SendMessageAsync(...)`, затем `Clients.Group($"match-{matchId}").SendAsync("MessageReceived", message)`;
   - исключение из сервиса в хабе **не** превращается в ProblemDetails (middleware работает только для HTTP). Ловить `ForbiddenException` / `ValidationException` и бросать `HubException(exception.Message)` — тогда клиент получит понятный текст. Это единственное место с `try/catch`, написать комментарий *почему*.
   - Имена методов с суффиксом `Async` клиент вызывает как есть (`"SendMessageAsync"`); записать имена методов и событий в `backend/dotnet/README.md` для фронта.
4. **Регистрация:**
   - в `AddChatModule`: `services.AddSignalR();`;
   - хаб нужно смапить в Host: в `Program.cs` после `app.MapControllers()` — `app.MapHub<ChatHub>("/hubs/chat");`. Host ссылается на `Chat.Infrastructure`, поэтому видит `ChatHub`. Другой вариант — метод-расширение `app.MapChatModule()` в `Chat.Infrastructure`; выбрать и записать.

**Тесты** (`ChatServiceTests.cs`, моки `IMatchingModuleApi` и `INotificationsModuleApi`):
- `SendMessageAsync_NotParticipant_ThrowsForbiddenException`;
- `SendMessageAsync_InactiveMatch_ThrowsForbiddenException`;
- `SendMessageAsync_EmptyBody_ThrowsValidationException`;
- `SendMessageAsync_FirstMessage_CreatesChatAndSavesMessage`;
- `SendMessageAsync_SecondMessage_ReusesChat`;
- `SendMessageAsync_Valid_NotifiesRecipient`.

Хаб юнит-тестами не покрываем (он тонкий) — проверяем вручную.

**Критерий готовности:**
- [ ] вручную: два браузера (или простая HTML-страница с `@microsoft/signalr` из CDN) с токенами двух пользователей с мэтчем — сообщения доходят без перезагрузки и сохраняются в `chat.messages`;
- [ ] без токена подключиться к `/hubs/chat` нельзя (401);
- [ ] пользователь без мэтча получает ошибку с понятным текстом;
- [ ] тесты выше проходят.

---

### CHAT-3. Список чатов и история (REST)

**Исполнитель:** Даня
**Зависит от:** CHAT-1, PROF-6, ASTRO-6

**Описание задания:**
Закрывает user stories «Видеть список мэтчей» (КП: фото, имя, последнее сообщение) и «Видеть совместимость в чате».

1. **DTO:**
   ```csharp
   public record ChatListItemDto(Guid MatchId, Guid PartnerUserId, Guid PartnerProfileId, string PartnerName,
       string? PartnerMainPhotoUrl, int? CompatibilityPercent, MessageDto? LastMessage, int UnreadCount,
       DateTime LastActivityAt);
   ```
   `LastActivityAt` = время последнего сообщения, а если сообщений нет — время мэтча.
2. **Сервис** `IChatService`:
   - `GetChatsAsync(Guid userId, ct)`:
     1. `matches = await _matching.GetActiveMatchesAsync(userId)` — список строим **от мэтчей**, а не от таблицы `chats`, потому что чата может ещё не быть;
     2. чаты по `match_id IN (...)`; для них одним запросом — последнее сообщение и число непрочитанных (`sender_id != userId && read_at == null`);
     3. пачкой — `GetProfileSummariesAsync(partnerIds)` и `GetCompatibilityPercentsAsync(userId, partnerIds)`;
     4. сортировать по `LastActivityAt` по убыванию.
   - `GetMessagesAsync(Guid userId, Guid matchId, DateTime? before, int limit, ct)`:
     - проверить доступ (`IsActiveMatchParticipantAsync`), иначе 403; чата нет — пустой список;
     - `limit` 1…100, по умолчанию 50;
     - `WHERE chat_id = … AND (before IS NULL OR sent_at < before) ORDER BY sent_at DESC LIMIT limit`, затем развернуть по возрастанию (так удобнее рисовать).
   - `MarkAsReadAsync(Guid userId, Guid matchId, ct)` — все сообщения **собеседника** в чате с `read_at == null` → `MarkAsRead(now)`.
3. **Контроллер** `Controllers/ChatController.cs`, `[Route("api/chat")]`, `[Authorize]`:
   - `GET api/chat/chats` → `200 IReadOnlyList<ChatListItemDto>`;
   - `GET api/chat/chats/{matchId:guid}/messages?before=2026-12-14T10:00:00Z&limit=50` → `200 IReadOnlyList<MessageDto>`, 403;
   - `POST api/chat/chats/{matchId:guid}/read` → `204`, 403.
4. После `MarkAsReadAsync` можно отправить собеседнику событие `MessagesRead` через `IHubContext<ChatHub>` — тогда у него обновятся галочки. Необязательно, решить по времени.

**Тесты:**
- `GetChatsAsync_MatchWithoutMessages_ReturnedWithNullLastMessage`;
- `GetChatsAsync_SortedByLastActivity`;
- `GetChatsAsync_UnreadCountsOnlyPartnerMessages`;
- `GetMessagesAsync_NotParticipant_ThrowsForbiddenException`;
- `GetMessagesAsync_WithBefore_ReturnsOlderPageWithoutDuplicates` (60 сообщений: страница 50 + страница 10, вместе — все 60 без повторов);
- `MarkAsReadAsync_MarksOnlyPartnerMessages`.

**Критерий готовности:**
- [ ] в Swagger список чатов показывает фото, имя, %, последнее сообщение и непрочитанные;
- [ ] история листается страницами без дублей;
- [ ] после `read` у чата `unreadCount = 0`;
- [ ] тесты выше проходят.

---

### CHAT-4. Чат после размэтча

**Исполнитель:** Даня
**Зависит от:** DEC-2, MATCH-5

**Описание задания:**
Закрывает user story «Разорвать мэтч» (часть Chat): «чат и мэтч удаляются у обоих». Шаги для варианта 1 из DEC-2 («Chat фильтрует»):

1. Убедиться, что все методы `ChatService` проверяют активность мэтча (`IsActiveMatchParticipantAsync`) — тогда после размэтча:
   - `GetChatsAsync` чат не показывает (его нет в `GetActiveMatchesAsync`);
   - `GetMessagesAsync`, `SendMessageAsync`, `JoinChatAsync` → 403 / `HubException`.
2. Уведомить собеседника, если он сейчас в чате: после размэтча фронт вызывает у себя обновление, а второму участнику нужно событие. Варианты: Matching не может вызвать Chat, поэтому
   - фронт того, кто размэтчил, после успешного `unmatch` вызывает в хабе `LeaveChatAsync(matchId)`, а хаб, видя неактивный мэтч, шлёт группе событие `ChatClosed`;
   - или при следующей попытке отправки второй участник получит ошибку и фронт закроет чат.
   Выбрать вместе с фронтендом, записать.
3. Физически удалить сообщения размэтченных пар — по решению DEC-2 (если выбран вариант 3 — `BackgroundService` раз в сутки удаляет чаты неактивных мэтчей старше N дней).

**Тесты:**
- `SendMessageAsync_AfterUnmatch_ThrowsForbiddenException`;
- `GetChatsAsync_AfterUnmatch_ChatNotReturned`;
- `GetMessagesAsync_AfterUnmatch_ThrowsForbiddenException`.

**Критерий готовности:**
- [ ] после размэтча чат пропал из списка у обоих, писать и читать историю нельзя;
- [ ] второй участник, если был в чате, видит, что чат закрыт (по выбранному способу);
- [ ] тесты выше проходят.

---

### CHAT-5. Проверка с фронта

**Исполнитель:** Даня + фронтенд
**Зависит от:** CHAT-2, WEB-10, DEV-5

**Описание задания:**
1. Локально: фронт на `npm run dev` (порт 5173), API на 5198. Проверить, что SignalR подключается с CORS (COM-1) и `accessTokenFactory`.
2. На стенде: подключение идёт через nginx (`/hubs/chat`) и cloudflared. В DevTools → Network → WS должен быть статус `101 Switching Protocols`. Если SignalR откатился на long polling — значит, прокси не пропускает WebSocket, вернуть задачу DEV-5.
3. Переподключение: остановить и снова запустить контейнер api — клиент с `withAutomaticReconnect()` должен переподключиться сам и снова войти в группу чата (`JoinChatAsync` в обработчике `onreconnected`).
4. Найденные проблемы — оформить задачами в нужный файл.

**Критерий готовности:**
- [ ] на стенде чат работает между двумя браузерами по WebSocket (а не long polling);
- [ ] после перезапуска api клиент переподключается сам, новые сообщения снова приходят без перезагрузки страницы.
