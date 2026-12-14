# Бэкенд: Matching

Новый модуль `backend/dotnet/Modules/Matching`, схема БД `matching`, контекст `MatchingDbContext`.
Карточку кандидата собирает Matching: данные человека — из `IProfilesModuleApi`, знак и % — из `IAstrologyModuleApi`. Уведомление о мэтче — через `INotificationsModuleApi`.
Как создать модуль — [guide-backend.md](guide-backend.md#1-новый-модуль-на-примере-matching) (там Matching и взят как пример).

По схеме БД `swipes` и `matches` ссылаются на `users.id`, поэтому везде храним **userId**.

---

### MATCH-1. Каркас модуля, свайпы и мэтчи в БД

**Исполнитель:**
**Зависит от:** PROF-6

**Описание задания:**
1. Создать модуль по [инструкции](guide-backend.md#1-новый-модуль-на-примере-matching). `Matching.Application` ссылается на `Profiles.Application`, `Astrology.Application`, `Notifications.Application` (только ради их `Contracts/`).
2. **Domain:**
   - enum `SwipeDecision { Like, Pass }`, enum `MatchStatus { Active, Unmatched }`;
   - `Swipe`: `Id`, `ActorId` (кто свайпнул), `TargetId` (кого), `Decision`, `CreatedAt`. В конструкторе: `actorId == targetId` → `ValidationException("Нельзя оценить самого себя.")`;
   - `Match`: `Id`, `UserAId`, `UserBId`, `Status`, `UnmatchedBy` (Guid?), `CreatedAt`, `UnmatchedAt` (DateTime?).
     - Конструктор `Match(Guid firstUserId, Guid secondUserId)` упорядочивает пару: `UserAId` — меньший `Guid`, `UserBId` — больший. Тогда у пары одна строка, как ни создавай.
     - `bool HasParticipant(Guid userId)` → `userId == UserAId || userId == UserBId`;
     - `Guid GetPartnerId(Guid userId)` → второй участник (если `userId` не участник — `ForbiddenException`);
     - `void Unmatch(Guid byUserId, DateTime now)` → проверка участника, `Status = Unmatched`, `UnmatchedBy`, `UnmatchedAt`. Если уже `Unmatched` — `ConflictException("Мэтч уже разорван.")`.
3. **Конфигурации:**
   - `swipes`: уникальный индекс `(actor_id, target_id)` — повторно оценить того же человека нельзя; индекс по `target_id` (для поиска встречного лайка);
   - `matches`: уникальный индекс `(user_a_id, user_b_id)`, индексы по `user_a_id` и `user_b_id`; enum'ы строкой.
4. Миграция `InitialMatching`.

**Тесты** (`MatchTests.cs`, `SwipeTests.cs`):
- `Constructor_ReversedUserIds_StoresOrderedPair`;
- `GetPartnerId_UserA_ReturnsUserB`;
- `Unmatch_NotParticipant_ThrowsForbiddenException`;
- `Unmatch_AlreadyUnmatched_ThrowsConflictException`;
- `Swipe_Constructor_SelfSwipe_ThrowsValidationException`.

**Критерий готовности:**
- [ ] модуль подключён в `Program.cs`, API запускается;
- [ ] миграция применяется на чистую БД, в схеме `matching` есть таблицы `swipes` и `matches` с индексами;
- [ ] тесты выше проходят.

---

### MATCH-2. Лента кандидатов

**Исполнитель:**
**Зависит от:** MATCH-1, ASTRO-6

**Описание задания:**
Закрывает user story «Видеть карточку кандидата» (КП: фото-карусель, имя, возраст, расстояние, солнечный знак, % совместимости, био).

1. **Расстояние** — `Domain/GeoDistance.cs`, статический метод `double GetKilometers(double lat1, double lon1, double lat2, double lon2)` по формуле гаверсинуса (радиус Земли 6371 км). Округлять до целых км в сервисе.
2. **DTO:**
   ```csharp
   public record CandidateCardDto(Guid UserId, Guid ProfileId, string Name, int Age, int DistanceKm,
       string? SunSign, int? CompatibilityPercent, string? Bio, IReadOnlyList<string> PhotoUrls);
   ```
3. **Сервис** `IFeedService.GetFeedAsync(Guid userId, int limit, ct)`:
   1. `limit` ограничить 1…20;
   2. собрать исключения: все `target_id` из своих свайпов + все партнёры по мэтчам (любого статуса — размэтченный тоже не должен вернуться);
   3. `candidateIds = await _profiles.FindCandidateUserIdsAsync(new CandidateFilter(userId, excluded, limit * 3), ct)` — берём с запасом, потому что потом сортируем по %;
   4. пачкой: `GetCandidateCardsAsync(candidateIds)`, `GetSunSignsAsync(candidateIds)`, `GetCompatibilityPercentsAsync(userId, candidateIds)`;
   5. свои координаты — из `GetCandidateCardsAsync(new[] { userId })` (там есть координаты города);
   6. собрать `CandidateCardDto`, отсортировать: сначала по `CompatibilityPercent` по убыванию, `null` — в конце; `Take(limit)`.
   Если у текущего пользователя нет профиля — `ValidationException("Заполните профиль, чтобы смотреть ленту.")`.
4. **Контроллер** `Controllers/MatchingController.cs`, `[Route("api/matching")]`, `[Authorize]`:
   - `GET api/matching/feed?limit=10` → `200 IReadOnlyList<CandidateCardDto>`, 400.
   Пустой список — нормальный ответ (кандидаты закончились), не 404.

**Тесты** (`FeedServiceTests.cs`, моки трёх контрактов):
- `GetFeedAsync_AlreadySwipedCandidate_PassedToExcludeList`;
- `GetFeedAsync_UnmatchedPartner_PassedToExcludeList`;
- `GetFeedAsync_SortsByCompatibilityDescNullsLast`;
- `GetFeedAsync_LimitAbove20_ReturnsAtMost20`;
- `GeoDistanceTests.GetKilometers_MoscowToSaintPetersburg_About634` (допуск ±5 км).

**Критерий готовности:**
- [ ] в Swagger лента возвращает карточки со всеми полями из КП;
- [ ] свайпнутые и размэтченные не возвращаются, себя пользователь не видит;
- [ ] тесты выше проходят.

---

### MATCH-3. Свайп: лайк и пропуск

**Исполнитель:**
**Зависит от:** MATCH-1, NOTIF-1

**Описание задания:**
Закрывает user stories «Лайкнуть понравившегося» и «Пропустить неподходящего».

1. **DTO:**
   ```csharp
   public record SwipeRequest([Required] Guid TargetUserId, [Required] SwipeDecision Decision);
   public record SwipeResultDto(bool IsMatch, Guid? MatchId);
   ```
2. **Сервис** `ISwipeService.SwipeAsync(Guid userId, SwipeRequest request, ct)`:
   1. уже есть свайп `(userId, target)` → `ConflictException("Вы уже оценили этого пользователя.")`;
   2. сохранить `Swipe`;
   3. если `Decision == Like` и есть встречный лайк `(target, userId, Like)` → создать `Match`, сохранить;
   4. после сохранения мэтча — уведомить **обоих**: два вызова `_notifications.CreateAsync(...)` с типом `NewMatch`, `actorId` — второй участник, `matchId` — Id мэтча, `title` «У вас новый мэтч!»;
   5. вернуть `SwipeResultDto`.
   Сохранение свайпа и мэтча — одним `SaveChangesAsync`, чтобы не получился мэтч без свайпа. Если двое лайкнули друг друга одновременно, второй `SaveChanges` упадёт на уникальном индексе `matches` — тогда найти уже созданный мэтч и вернуть `IsMatch = true`.
3. **Контроллер:** `POST api/matching/swipes` → `200 SwipeResultDto`, 400, 409.
   Пример: `{ "targetUserId": "…", "decision": "like" }` → `{ "isMatch": true, "matchId": "…" }`.

**Тесты** (`SwipeServiceTests.cs`):
- `SwipeAsync_LikeWithoutReciprocal_NoMatch`;
- `SwipeAsync_MutualLike_CreatesExactlyOneMatch`;
- `SwipeAsync_LikeAfterTheirPass_NoMatch`;
- `SwipeAsync_RepeatSwipe_ThrowsConflictException`;
- `SwipeAsync_SelfSwipe_ThrowsValidationException`;
- `SwipeAsync_MutualLike_NotifiesBothUsers` (`Verify(..., Times.Exactly(2))`).

**Критерий готовности:**
- [ ] в Swagger двумя пользователями: взаимный лайк → `isMatch: true`, в `matching.matches` одна строка;
- [ ] у обоих появилось уведомление (`GET api/notifications`, после NOTIF-2);
- [ ] тесты выше проходят.

---

### MATCH-4. Список мэтчей

**Исполнитель:**
**Зависит от:** MATCH-3

**Описание задания:**
Закрывает user story «Видеть список мэтчей» без последнего сообщения. Последнее сообщение Matching знать не может (Chat зависит от Matching, обратная зависимость дала бы цикл), поэтому полный список для экрана с сообщениями отдаёт `GET api/chat/chats` (CHAT-3). Этот эндпоинт нужен, пока Chat не готов, и для профиля «мои мэтчи».

1. **DTO:** `record MatchDto(Guid MatchId, Guid PartnerUserId, Guid PartnerProfileId, string PartnerName, int PartnerAge, string? PartnerMainPhotoUrl, int? CompatibilityPercent, DateTime CreatedAt)`.
2. **Сервис** `IMatchService.GetMyMatchesAsync(Guid userId, ct)`:
   - активные мэтчи, где пользователь `UserAId` или `UserBId`, новые сверху;
   - данные партнёров — пачкой `GetProfileSummariesAsync`, % — `GetCompatibilityPercentsAsync`.
   - Если у партнёра нет профиля (удалил аккаунт) — пропустить мэтч.
3. **Контроллер:** `GET api/matching/matches` → `200 IReadOnlyList<MatchDto>`.

**Тесты:**
- `GetMyMatchesAsync_ReturnsOnlyActiveMatchesOfUser`;
- `GetMyMatchesAsync_UserIsUserB_ReturnsPartnerA`;
- `GetMyMatchesAsync_CallsProfilesOnceForAllPartners` (`Times.Once`).

**Критерий готовности:**
- [ ] после взаимного лайка мэтч виден у обоих с данными партнёра и %;
- [ ] размэтченные не показываются;
- [ ] тесты выше проходят.

---

### MATCH-5. Размэтч

**Исполнитель:**
**Зависит от:** MATCH-3, DEC-2

**Описание задания:**
Закрывает user story «Разорвать мэтч» (часть Matching). КП: кнопка «Размэтчить» с подтверждением, чат и мэтч удаляются у обоих, пользователь больше не появляется в свайпах.

1. **Сервис** `IMatchService.UnmatchAsync(Guid userId, Guid matchId, ct)`:
   - мэтча нет → `NotFoundException`;
   - пользователь не участник → `ForbiddenException` (вызывается внутри `match.Unmatch`);
   - `match.Unmatch(userId, DateTime.UtcNow)`, сохранить.
   - Мэтч **не удаляем** физически: по строке `Unmatched` лента понимает, что этих двоих больше нельзя показывать друг другу (MATCH-2 уже исключает всех партнёров по мэтчам любого статуса).
2. **Контроллер:** `POST api/matching/matches/{matchId:guid}/unmatch` → `204`, 403, 404, 409.
3. **Чат:** что происходит с чатом — по решению DEC-2. Если выбран вариант 1 («Chat фильтрует»), в этой задаче больше ничего не нужно: Chat сам увидит через `IMatchingModuleApi`, что мэтч неактивен (CHAT-4). Если вариант 2 — эндпоинт размэтча переезжает в Chat, а здесь остаётся только метод в `IMatchingModuleApi.UnmatchAsync`.
4. Повторный размэтч → 409 (это даёт `Match.Unmatch`).

**Тесты:**
- `UnmatchAsync_Participant_SetsStatusUnmatched`;
- `UnmatchAsync_NotParticipant_ThrowsForbiddenException`;
- `UnmatchAsync_UnknownMatch_ThrowsNotFoundException`;
- `GetFeedAsync_AfterUnmatch_PartnerExcludedForBoth` (в `FeedServiceTests`).

**Критерий готовности:**
- [ ] в Swagger: размэтч → мэтч пропал из `GET matches` у обоих, человек не появляется в ленте у обоих;
- [ ] чужой мэтч → 403, повторный → 409;
- [ ] тесты выше проходят.

---

### MATCH-6. Contracts для Chat

**Исполнитель:**
**Зависит от:** MATCH-3; сигнатуры согласовать с Даней

**Описание задания:**
Chat проверяет, можно ли писать, и строит список чатов от активных мэтчей.

1. `Application/Contracts/IMatchingModuleApi.cs`:
   ```csharp
   public interface IMatchingModuleApi
   {
       /// true, если мэтч существует, активен и пользователь — его участник.
       Task<bool> IsActiveMatchParticipantAsync(Guid matchId, Guid userId, CancellationToken ct);

       /// Активные мэтчи пользователя: Id мэтча, Id партнёра, когда создан.
       Task<IReadOnlyList<MatchInfo>> GetActiveMatchesAsync(Guid userId, CancellationToken ct);

       /// Мэтч по Id (любого статуса) или null.
       Task<MatchInfo?> GetMatchAsync(Guid matchId, Guid userId, CancellationToken ct);
   }

   public record MatchInfo(Guid MatchId, Guid PartnerUserId, bool IsActive, DateTime CreatedAt);
   ```
   `GetMatchAsync` принимает `userId`, чтобы сразу вернуть «партнёра» с точки зрения этого пользователя; если пользователь не участник — `null`.
2. Реализация `Infrastructure/Contracts/MatchingModuleApi.cs`, регистрация в `AddMatchingModule`.

**Тесты:**
- `IsActiveMatchParticipantAsync_UnmatchedMatch_ReturnsFalse`;
- `IsActiveMatchParticipantAsync_NotParticipant_ReturnsFalse`;
- `GetActiveMatchesAsync_ReturnsPartnerIdsFromBothSides`.

**Критерий готовности:**
- [ ] интерфейс в `Contracts`, реализация зарегистрирована;
- [ ] Даня подтвердил, что этого хватает для Chat;
- [ ] тесты выше проходят.
