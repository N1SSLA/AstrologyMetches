# Бэкенд: Astrology

Новый модуль `backend/dotnet/Modules/Astrology`, схема БД `astrology`, контекст `AstrologyDbContext`.
Расчёты делает AstroService (Python), модуль только вызывает его по HTTP и хранит результаты. Данные рождения берёт через `IProfilesModuleApi.GetBirthDataAsync`.
Как создать модуль — [guide-backend.md](guide-backend.md#1-новый-модуль-на-примере-matching).

**Таблицы по схеме БД** (`notes/db_scheme.png`) и что к ним добавляем:

| Таблица | Колонки по схеме | Добавляем (согласовать, обновить drawio) |
|---|---|---|
| `natal_charts` | id, birth_data_id, element, dominant_planet, interpretation | `user_id` (искать карту по пользователю без похода в Profiles), `calculated_at`, `birth_data_updated_at` (DEC-4) |
| `natal_positions` | id, chart_id, point_code, longitude, zodiac_sign, house_number, interpretation | — |
| `compatibility_reports` | id, chart_a_id, chart_b_id, total_score, summary, communication_advice | `calculated_at` |
| `compatibility_aspects` | id, report_id, point_a_code, point_b_code, aspect_type, angle_degrees, orb_degrees, pair_weight, accuracy_factor, signed_score, interpretation | — |
| `compatibility_scores` | id, report_id, category_code, score_percent, interpretation | — |
| `horoscopes` | id, chart_id, forecast_date, text, date_advice | — |

`point_code` — строковый код точки: `SUN`, `MOON`, `MERCURY`, `VENUS`, `MARS`, `JUPITER`, `SATURN`, `URANUS`, `NEPTUNE`, `PLUTO`, `ASC`. Точный список и знаки (`ARIES`…`PISCES`) берём из контракта AstroService (ASVC-1).

---

### ASTRO-1. Каркас модуля и клиент AstroService

**Исполнитель:**
**Зависит от:** ASVC-1 (контракт)

**Описание задания:**
1. Создать модуль Astrology по [инструкции](guide-backend.md#1-новый-модуль-на-примере-matching): три проекта, `AstrologyDbContext` (схема `astrology`), `AddAstrologyModule`, тест-проект `AstrologyMatches.Astrology.Tests`, подключение в `Program.cs`. `Astrology.Application` ссылается на `Profiles.Application` (для `IProfilesModuleApi`).
2. **Интерфейс клиента** `Application/AstroService/IAstroServiceClient.cs`:
   ```csharp
   public interface IAstroServiceClient
   {
       Task<NatalChartResult> CalculateNatalChartAsync(NatalChartInput input, CancellationToken ct);
       Task<CompatibilityResult> CalculateCompatibilityAsync(NatalChartResult chartA, NatalChartResult chartB, CancellationToken ct);
       Task<HoroscopeResult> GetDailyHoroscopeAsync(NatalChartResult chart, DateOnly date, CancellationToken ct);
   }
   ```
   Поля `NatalChartInput`, `NatalChartResult` и других `record` — **ровно по контракту ASVC-1**, свои поля не придумывать. Эти типы внутренние: наружу модуля и в API не отдаются.
3. **Настоящий клиент** `Infrastructure/AstroService/AstroServiceClient.cs` — typed `HttpClient`:
   - настройки `AstroServiceOptions` (секция `AstroService`): `BaseUrl`, `TimeoutSeconds` (по умолчанию 10), `UseFake` (bool). В `appsettings.json` добавить секцию без секретов;
   - регистрация: `services.AddHttpClient<IAstroServiceClient, AstroServiceClient>(client => { client.BaseAddress = ...; client.Timeout = ...; });`
   - запрос — `PostAsJsonAsync`, ответ — `ReadFromJsonAsync<T>`;
   - если сервис не ответил (`HttpRequestException`, `TaskCanceledException` по таймауту) или вернул 5xx → бросить `ExternalServiceException("Сервис астрологических расчётов недоступен. Попробуйте позже.")`, в лог — `LogError` с кодом ответа;
   - если вернул 400 → `ValidationException` с текстом ошибки из ответа сервиса.
4. **Новое исключение** `Shared/Exceptions/ExternalServiceException.cs` и строка в `ExceptionHandlingMiddleware.GetStatusCode`: `ExternalServiceException => StatusCodes.Status503ServiceUnavailable`, заголовок «Сервис недоступен». Согласовать с Даней (это Host).
5. **Фейковый клиент** `Infrastructure/AstroService/FakeAstroServiceClient.cs`:
   - солнечный знак считает по дате рождения простой таблицей диапазонов дат (21.03–19.04 — Овен и т.д.), остальные планеты — фиксированные значения;
   - совместимость — детерминированное число от 40 до 95 (например, по сумме хешей двух дат), 3–4 фиксированных аспекта: часть гармоничных, часть напряжённых;
   - гороскоп — шаблонный текст со знаком и датой.
   - В `AddAstrologyModule`: если `UseFake == true` → `services.AddScoped<IAstroServiceClient, FakeAstroServiceClient>()`, иначе `AddHttpClient<...>`. Локально и на стенде, пока AstroService не готов, `UseFake = true`.

**Тесты:**
- `AstroServiceClientTests`: подменить `HttpMessageHandler` своим классом-заглушкой (`class StubHttpMessageHandler : HttpMessageHandler`), который возвращает заранее заданный JSON:
  - `CalculateNatalChartAsync_ValidResponse_ParsesPositions`;
  - `CalculateNatalChartAsync_ServerError_ThrowsExternalServiceException`;
  - `CalculateNatalChartAsync_BadRequest_ThrowsValidationException`.
- `FakeAstroServiceClientTests.CalculateNatalChartAsync_BirthDate15April_ReturnsAriesSun`.

**Критерий готовности:**
- [ ] модуль подключён, API запускается, `dotnet build` без предупреждений;
- [ ] при `UseFake = false` и выключенном AstroService запрос, который ходит в сервис, возвращает **503** с `ProblemDetails`, а не 500;
- [ ] тесты выше проходят.

---

### ASTRO-2. Натальная карта

**Исполнитель:**
**Зависит от:** ASTRO-1, PROF-6

**Описание задания:**
Закрывает user story «Видеть свою натальную карту» (КП: Солнце, Луна, Асцендент, стихия, доминирующая планета) и астрологическую часть «Открыть профиль собеседника».

1. **Domain:**
   - `NatalChart`: `Id`, `UserId`, `BirthDataId`, `Element` (string), `DominantPlanet` (string), `Interpretation` (string?), `CalculatedAt`, `BirthDataUpdatedAt`, `List<NatalPosition> Positions`;
   - `NatalPosition`: `Id`, `ChartId`, `PointCode`, `Longitude` (double), `ZodiacSign`, `HouseNumber` (int?), `Interpretation` (string?);
   - метод `NatalChart.GetSign(string pointCode)` → знак точки или `null` (например, Асцендента нет, если время неизвестно).
2. **Конфигурации и миграция** `InitialAstrology`: уникальный индекс `natal_charts.user_id`; FK `natal_positions.chart_id → natal_charts.id` с каскадным удалением (это одна схема).
3. **Сервис** `INatalChartService` / `NatalChartService`:
   - `CalculateAsync(Guid userId, ct)`:
     1. `birthData = await _profiles.GetBirthDataAsync(userId, ct)`; `null` → `ValidationException("Сначала укажите дату, время и место рождения.")`;
     2. вызвать `_astroClient.CalculateNatalChartAsync(...)`;
     3. если карта у пользователя уже есть — удалить старые позиции и обновить поля, иначе создать; `CalculatedAt = UtcNow`, `BirthDataUpdatedAt = birthData.UpdatedAt`;
     4. сохранить и вернуть `NatalChartDto`.
   - `GetMyAsync(Guid userId, ct)` — карты нет → `NotFoundException("Натальная карта ещё не рассчитана.")`.
   - `GetForUserAsync(Guid currentUserId, Guid targetUserId, ct)` — карта другого человека. Если у него `HideBirthTime == true` (узнаём из `GetBirthDataAsync`), то **убрать Асцендент и номера домов**: по ним можно восстановить время рождения.
4. **DTO:**
   ```csharp
   public record NatalChartDto(string SunSign, string? MoonSign, string? Ascendant, string Element,
       string DominantPlanet, string? Interpretation, DateTime CalculatedAt,
       IReadOnlyList<NatalPositionDto> Positions);

   public record NatalPositionDto(string PointCode, string ZodiacSign, double Longitude, int? HouseNumber, string? Interpretation);
   ```
   `SunSign`, `MoonSign`, `Ascendant` заполняются в сервисе через `chart.GetSign(...)`.
5. **Контроллер** `Controllers/NatalChartController.cs`, `[Route("api/astrology/natal-chart")]`, `[Authorize]`:
   - `POST api/astrology/natal-chart` — посчитать или пересчитать свою → `200 NatalChartDto`, 400, 503;
   - `GET api/astrology/natal-chart/me` → `200`, 404;
   - `GET api/astrology/natal-chart/{userId:guid}` → `200`, 404.

**Тесты** (`NatalChartServiceTests.cs`, моки `IProfilesModuleApi` и `IAstroServiceClient`):
- `CalculateAsync_NoBirthData_ThrowsValidationException`;
- `CalculateAsync_FirstTime_SavesChartWithPositions`;
- `CalculateAsync_SecondTime_ReplacesPositions` (позиций не становится вдвое больше);
- `GetForUserAsync_HiddenBirthTime_ReturnsWithoutAscendantAndHouses`;
- `GetMyAsync_NoChart_ThrowsNotFoundException`.

**Критерий готовности:**
- [ ] в Swagger: данные рождения → `POST natal-chart` → `GET natal-chart/me` показывает Солнце, Луну, Асцендент, стихию и доминирующую планету;
- [ ] чужая карта при скрытом времени приходит без Асцендента и домов;
- [ ] тесты выше проходят.

---

### ASTRO-3. Пересчёт при изменении данных рождения

**Исполнитель:**
**Зависит от:** DEC-4, ASTRO-2

**Описание задания:**
Если пользователь поменял данные рождения, старая карта и отчёты совместимости с ним становятся неверными. Profiles не может вызвать Astrology (это был бы цикл), поэтому Astrology проверяет сам. Ниже — шаги для варианта 1 из DEC-4 («сравниваем `UpdatedAt`»); если команда выберет другой — переписать задачу.

1. В `INatalChartService` добавить метод `Task<NatalChart?> GetActualChartAsync(Guid userId, CancellationToken ct)`. Он возвращает сущность, а не DTO, потому что им пользуются другие сервисы модуля (совместимость, гороскоп); контроллер его не вызывает.
   - взять `birthData` из `IProfilesModuleApi`; если её нет → вернуть `null`;
   - взять карту из БД; если карты нет или `chart.BirthDataUpdatedAt < birthData.UpdatedAt` → пересчитать (логика из `CalculateAsync`) и вернуть новую;
   - иначе вернуть карту из БД.
2. `GetMyAsync`, `GetForUserAsync`, а также совместимость (ASTRO-4) и гороскоп (ASTRO-5) берут карту только через `GetActualChartAsync`.
3. При пересчёте карты удалить отчёты совместимости, где участвует эта карта (`chart_a_id` или `chart_b_id`), и её гороскопы. Они пересчитаются при следующем запросе.

**Тесты:**
- `GetMyAsync_BirthDataChangedAfterCalculation_Recalculates` (мок AstroService вызван второй раз);
- `GetMyAsync_BirthDataNotChanged_UsesStoredChart` (`Times.Once`);
- `CalculateAsync_Recalculation_DeletesOldCompatibilityReports`.

**Критерий готовности:**
- [ ] вручную: поменяли место рождения → `GET natal-chart/me` возвращает новую карту без ручного `POST`;
- [ ] отчёт совместимости с этим пользователем после изменения считается заново;
- [ ] тесты выше проходят.

---

### ASTRO-4. Совместимость

**Исполнитель:**
**Зависит от:** ASTRO-2, ASVC-3

**Описание задания:**
Закрывает user stories «Видеть % совместимости» (итог 0–100) и «Детальный анализ совместимости» (какие аспекты дают гармонию, а какие — напряжение).

1. **Domain:**
   - `CompatibilityReport`: `Id`, `ChartAId`, `ChartBId`, `TotalScore` (int, 0–100), `Summary`, `CommunicationAdvice`, `CalculatedAt`, `List<CompatibilityAspect> Aspects`, `List<CompatibilityScore> Scores`;
   - `CompatibilityAspect`: поля по схеме (`PointACode`, `PointBCode`, `AspectType`, `AngleDegrees`, `OrbDegrees`, `PairWeight`, `AccuracyFactor`, `SignedScore`, `Interpretation`). Гармония или напряжение определяется знаком `SignedScore`: `> 0` — гармония, `< 0` — напряжение;
   - `CompatibilityScore`: `CategoryCode` (например, `LOVE`, `COMMUNICATION`, `VALUES` — по контракту), `ScorePercent`, `Interpretation`.
   - Пара карт хранится **упорядоченно**: в конструкторе `ChartAId = min(a, b)`, `ChartBId = max(a, b)` (сравнение `Guid.CompareTo`). Тогда отчёт A–B и B–A — одна строка.
2. **Конфигурация:** уникальный индекс `(chart_a_id, chart_b_id)`, каскадное удаление аспектов и оценок вместе с отчётом.
3. **Сервис** `ICompatibilityService` / `CompatibilityService.GetAsync(Guid currentUserId, Guid otherUserId, ct)`:
   1. `currentUserId == otherUserId` → `ValidationException`;
   2. обе карты — через `GetActualChartAsync` (ASTRO-3). Если у кого-то нет данных рождения → `ValidationException("У пользователя не указаны данные рождения.")`;
   3. найти отчёт по упорядоченной паре; если есть — вернуть его (это и есть кеш);
   4. если нет — вызвать `_astroClient.CalculateCompatibilityAsync`, сохранить отчёт, вернуть.
   Если два запроса одновременно создают один отчёт, второй упадёт на уникальном индексе (`DbUpdateException`) — тогда перечитать отчёт из БД.
4. **DTO:**
   ```csharp
   public record CompatibilityDto(Guid OtherUserId, int TotalScore, string Summary, string CommunicationAdvice,
       IReadOnlyList<CompatibilityScoreDto> Scores, IReadOnlyList<CompatibilityAspectDto> Aspects);

   public record CompatibilityScoreDto(string CategoryCode, int ScorePercent, string? Interpretation);

   public record CompatibilityAspectDto(string PointACode, string PointBCode, string AspectType,
       double OrbDegrees, double SignedScore, bool IsHarmonious, string? Interpretation);
   ```
   `IsHarmonious = SignedScore > 0` — считать в сервисе. Фронт по нему красит аспект в зелёный или красный.
5. **Контроллер** `Controllers/CompatibilityController.cs`: `GET api/astrology/compatibility/{userId:guid}` → `200 CompatibilityDto`, 400, 404, 503.

**Тесты:**
- `GetAsync_FirstRequest_CallsAstroServiceAndSavesReport`;
- `GetAsync_SecondRequest_UsesStoredReport` (`Times.Once`);
- `GetAsync_ReverseOrder_ReturnsSameReport` (A→B, затем B→A — один вызов сервиса);
- `GetAsync_SameUser_ThrowsValidationException`;
- `GetAsync_OtherHasNoBirthData_ThrowsValidationException`;
- `CompatibilityReport_Constructor_OrdersChartIds`.

**Критерий готовности:**
- [ ] в Swagger под двумя пользователями: % одинаковый с обеих сторон, в 0–100, у каждого аспекта есть `isHarmonious`;
- [ ] в БД на пару одна строка `compatibility_reports`;
- [ ] тесты выше проходят.

---

### ASTRO-5. Гороскоп на день

**Исполнитель:**
**Зависит от:** ASTRO-2, ASVC-4

**Описание задания:**
Закрывает user story «Получать гороскоп» (блок на главном экране).

1. **Domain** `Horoscope`: `Id`, `ChartId`, `ForecastDate` (`DateOnly`), `Text`, `DateAdvice` (string?). Уникальный индекс `(chart_id, forecast_date)`.
2. **Сервис** `IHoroscopeService.GetTodayAsync(Guid userId, ct)`:
   1. карта через `GetActualChartAsync`; карты нет и данных рождения нет → `ValidationException("Чтобы получать гороскоп, укажите данные рождения.")`;
   2. «сегодня» — по часовому поясу пользователя, а не по UTC:
      ```csharp
      TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById(birthData.TimezoneId);
      DateOnly today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
      ```
      (часовой пояс берём из данных рождения; если позже понадобится текущий город — отдельная задача);
   3. есть гороскоп на `(chart, today)` в БД — вернуть; нет — запросить у AstroService, сохранить, вернуть.
   Для тестов текущее время лучше получать через `TimeProvider` (встроен в .NET) — его можно подменить в тесте. Зарегистрировать `services.AddSingleton(TimeProvider.System)` в Host, если ещё нет.
3. **DTO:** `record HoroscopeDto(DateOnly Date, string SunSign, string Text, string? DateAdvice)`.
4. **Контроллер** `Controllers/HoroscopeController.cs`: `GET api/astrology/horoscope/today` → `200 HoroscopeDto`, 400, 503.
5. Старые гороскопы можно не удалять (их мало); если захотите чистить — отдельная задача.

**Тесты:**
- `GetTodayAsync_TwiceSameDay_CallsAstroServiceOnce`;
- `GetTodayAsync_NextDay_RequestsNewHoroscope` (сдвиг через фейковый `TimeProvider`);
- `GetTodayAsync_UtcIsYesterdayButMoscowIsToday_UsesLocalDate` (например, 22:30 UTC = 01:30 по Москве следующего дня).

**Критерий готовности:**
- [ ] в Swagger `GET horoscope/today` возвращает текст на сегодняшнюю дату;
- [ ] повторный запрос в тот же день не ходит в AstroService (видно по логам или тесту);
- [ ] тесты выше проходят.

---

### ASTRO-6. Contracts для Matching и Chat

**Исполнитель:**
**Зависит от:** ASTRO-4; сигнатуры согласовать с авторами Matching и Chat

**Описание задания:**
Лента и список чатов показывают знак и % совместимости для многих людей сразу, поэтому методы — пачкой.

1. `Application/Contracts/IAstrologyModuleApi.cs`:
   ```csharp
   public interface IAstrologyModuleApi
   {
       /// Солнечный знак по userId. Если карты нет — человека нет в словаре.
       Task<IReadOnlyDictionary<Guid, string>> GetSunSignsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);

       /// % совместимости текущего пользователя с каждым из списка. null — посчитать нельзя (нет данных рождения).
       Task<IReadOnlyDictionary<Guid, int?>> GetCompatibilityPercentsAsync(Guid userId, IReadOnlyCollection<Guid> otherUserIds, CancellationToken ct);
   }
   ```
2. Реализация `Infrastructure/Contracts/AstrologyModuleApi.cs`:
   - `GetSunSignsAsync` — один запрос: карты по `user_id IN (...)` вместе с позицией `SUN`;
   - `GetCompatibilityPercentsAsync` — для каждого собеседника через `CompatibilityService`; ошибки по одному человеку (нет данных рождения — `ValidationException`) **ловить и класть `null`**, а не ронять всю ленту. Если AstroService недоступен — тоже `null` + `LogWarning`.
   - Это единственное место, где `try/catch` оправдан: контракт обещает не бросать исключения из-за одного человека. Написать комментарий *почему*.
3. Регистрация в `AddAstrologyModule`.

**Тесты:**
- `GetCompatibilityPercentsAsync_OneWithoutBirthData_ReturnsNullForHimAndValuesForOthers`;
- `GetCompatibilityPercentsAsync_AstroServiceDown_ReturnsNulls`;
- `GetSunSignsAsync_UserWithoutChart_NotInDictionary`.

**Критерий готовности:**
- [ ] интерфейс в `Contracts`, реализация зарегистрирована;
- [ ] авторы Matching и Chat подтвердили сигнатуры;
- [ ] тесты выше проходят.

---

### ASTRO-7. Переключиться на настоящий AstroService

**Исполнитель:**
**Зависит от:** ASVC-2…ASVC-4, DEV-4

**Описание задания:**
1. Локально запустить AstroService (Docker-образ из ASVC-6) и указать `AstroService:BaseUrl` в user-secrets или `appsettings.Development.json`, `UseFake = false`.
2. Прогнать сценарий в Swagger: данные рождения → карта → совместимость двух пользователей → гороскоп. Сравнить карту для известной даты со справочным калькулятором (тот же, что в тестах ASVC-2).
3. Если формат ответа разошёлся с контрактом — исправить клиент или контракт вместе с Никитой, добавить тест на этот случай.
4. На стенде: `AstroService__UseFake=false`, `AstroService__BaseUrl=http://astro:<порт>` (передать devops для compose).

**Критерий готовности:**
- [ ] локально и на стенде карта, совместимость и гороскоп считаются настоящим сервисом;
- [ ] карта для контрольной даты совпадает со справочным калькулятором;
- [ ] `UseFake=true` остаётся рабочим вариантом для локальной разработки без Python.
