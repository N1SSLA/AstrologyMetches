# Бэкенд: Profiles

Модуль `backend/dotnet/Modules/Profiles`, схема БД `profiles`, контекст `ProfilesDbContext`.
Уже есть: `Profile` (только `Id`, `UserId`), `ProfilePhoto`, `IPhotoStorage` + `MinioPhotoStorage`, `ProfilePhotoService`, `ProfilePhotosController`.
Сейчас профиль нельзя создать через API, поэтому `POST api/profiles/me/photos` всегда отвечает 404 («Сначала заполните профиль»).

Принятые решения (`notes/user_story.md`, «Ответы на вопросы», и `notes/architecture.md`):
- `looking_for` — `male` / `female` / `any`, используется для фильтра ленты;
- город профиля и место рождения выбираются из справочника `profiles.cities`;
- чужой профиль видит любой авторизованный пользователь, но без скрытого времени рождения.

Новые таблицы и колонки добавляем в тот же `ProfilesDbContext` новыми миграциями. Как делать миграцию — [guide-backend.md](guide-backend.md#4-миграция).

---

### PROF-1. Сверить схему со схемой БД

**Исполнитель:**
**Зависит от:** —

**Описание задания:**
На схеме `notes/db_scheme.png` у `profiles` поле `city` — строка, а у `birth_data` — `birth_place` строкой и отдельно `latitude`, `longitude`, `timezone_id`. После решения от 2026-11-16 город выбирается из справочника, поэтому схему нужно обновить до миграций. Что поменять в `notes/db_scheme.drawio`:

1. Добавить таблицу `cities`:
   | колонка | тип | примечание |
   |---|---|---|
   | `id` | uuid, PK | |
   | `name` | varchar(100) | «Москва» |
   | `region` | varchar(100) | «Московская область» или страна — чтобы различать одноимённые города |
   | `latitude` | double precision | |
   | `longitude` | double precision | |
   | `timezone_id` | varchar(64) | IANA: `Europe/Moscow` |
2. В `profiles`: `city` → `city_id` (uuid, FK на `cities.id` — это одна схема, FK можно).
3. В `birth_data`: `birth_place` → `birth_city_id` (FK на `cities.id`). Колонки `latitude`, `longitude`, `timezone_id` оставляем: при сохранении копируем их из города, чтобы данные рождения не менялись, если справочник поправят.
4. В `birth_data` добавить `updated_at` (timestamptz) — нужен Astrology, чтобы понять, что карту пора пересчитать (DEC-4).
5. Проверить, что `interests` в `profiles` остаётся: храним как `text[]` (список строк).

Потом переэкспортировать `db_scheme.png` и показать изменения команде (в чате или на созвоне).

**Критерий готовности:**
- [ ] `db_scheme.drawio` и `db_scheme.png` обновлены и закоммичены;
- [ ] команда подтвердила изменения схемы;
- [ ] в `notes/architecture.md` есть строка с датой о переходе на `city_id` / `birth_city_id`.

---

### PROF-2. Справочник городов

**Исполнитель:**
**Зависит от:** PROF-1

**Описание задания:**
Нужен для user stories «Заполнить профиль» и «Указать время и место рождения».

1. **Domain:** `AstrologyMatches.Profiles.Domain/City.cs`
   ```csharp
   public class City
   {
       public Guid Id { get; private set; }
       public string Name { get; private set; }
       public string Region { get; private set; }
       public double Latitude { get; private set; }
       public double Longitude { get; private set; }
       public string TimezoneId { get; private set; }   // IANA, "Europe/Moscow"
   }
   ```
   Публичный конструктор не нужен: города только заливаются миграцией и читаются.
2. **Конфигурация:** `Persistence/CityConfiguration.cs` — `ToTable("cities")`, `Name` и `Region` `HasMaxLength(100)`, `TimezoneId` `HasMaxLength(64)`, индекс по `Name`.
3. **Данные:** список из 100–200 крупных городов России и СНГ.
   - Источник — открытый датасет (например, GeoNames `cities15000`), отфильтрованный по странам. Ссылку на источник записать в `backend/dotnet/README.md`.
   - Залить через `builder.HasData(...)` в `CityConfiguration` с **фиксированными** `Guid` (иначе каждая миграция будет пересоздавать строки). Данные удобно держать в отдельном классе `Persistence/Seed/CitySeed.cs`.
   - Миграция `AddCities`.
4. **DbContext:** `DbSet<City> Cities` в `IProfilesDbContext` и `ProfilesDbContext`.
5. **DTO:** `Application/Dtos/CityDto.cs` — `record CityDto(Guid Id, string Name, string Region)`. Координаты и timezone клиенту не нужны.
6. **Сервис:** `Application/Services/ICityService.cs` + `CityService.cs`, метод
   `Task<IReadOnlyList<CityDto>> SearchAsync(string search, int limit, CancellationToken cancellationToken)`:
   - `search` обрезать по пробелам; если короче 2 символов — вернуть пустой список;
   - поиск по началу названия без учёта регистра: `EF.Functions.ILike(c.Name, search + "%")`. В InMemory-тестах `ILike` не работает, поэтому для тестируемости можно использовать `c.Name.ToLower().StartsWith(search.ToLower())`;
   - сортировка по `Name`, `Take(limit)`; `limit` ограничить сверху 20.
7. **Контроллер:** `Controllers/CitiesController.cs`, `[Route("api/profiles/cities")]`, `[Authorize]`:
   - `GET api/profiles/cities?search=мос&limit=10` → `200 [{ "id": "…", "name": "Москва", "region": "Россия" }]`.

**Тесты** (`tests/AstrologyMatches.Profiles.Tests/CityServiceTests.cs`):
- `SearchAsync_PrefixInOtherCase_ReturnsMatchingCities`;
- `SearchAsync_TooShortSearch_ReturnsEmptyList`;
- `SearchAsync_LimitGreaterThanMax_ReturnsAtMost20`.

**Критерий готовности:**
- [ ] после `database update` в `profiles.cities` есть города, повторный `migrations add` не создаёт пустую миграцию с пересозданием данных;
- [ ] `GET api/profiles/cities?search=мос` в Swagger возвращает Москву;
- [ ] три теста выше проходят.

---

### PROF-3. Анкета: создание, просмотр, редактирование

**Исполнитель:**
**Зависит от:** PROF-2

**Описание задания:**
Закрывает user stories «Заполнить профиль» и «Менять данные профиля».

1. **Domain:**
   - enum `Gender { Male, Female }` и enum `LookingFor { Male, Female, Any }` — каждый в своём файле;
   - в `Profile.cs` добавить свойства:
     ```csharp
     public string Name { get; private set; }
     public string LastName { get; private set; }
     public string? MiddleName { get; private set; }
     public DateOnly BirthDate { get; private set; }
     public Gender Gender { get; private set; }
     public LookingFor LookingFor { get; private set; }
     public Guid CityId { get; private set; }
     public string? Bio { get; private set; }
     public List<string> Interests { get; private set; } = new();
     public DateTime CreatedAt { get; private set; }
     public DateTime UpdatedAt { get; private set; }
     public const int MinAge = 18;
     ```
   - заменить конструктор `Profile(Guid userId)` на конструктор со всеми полями и добавить метод `Update(...)` с теми же параметрами, кроме `userId`. Оба вызывают общую приватную проверку:
     - `Name`, `LastName` не пустые;
     - `BirthDate` не в будущем и возраст ≥ `MinAge` — иначе `ValidationException("Возраст должен быть не меньше 18 лет.")`;
     - `Interests` — не больше 10 штук, каждый до 30 символов.
   - метод `public int GetAge(DateOnly today)` — полных лет на дату (учесть, что день рождения в этом году мог ещё не наступить). Пригодится Matching и чужому профилю.
   - тест `ProfilePhotoServiceTests` создаёт `new Profile(userId)` — поправить его под новый конструктор.
2. **Конфигурация** `ProfileConfiguration`: длины `Name`, `LastName`, `MiddleName` — 50, `Bio` — 500; enum'ы строкой (`HasConversion<string>()`); `Interests` Npgsql сам сохранит как `text[]`; FK `CityId → cities.id`.
3. **Миграция** `AddProfileFields`. В таблице уже могут быть строки с одним `user_id` (созданные в тестах) — на локальной БД их можно удалить перед миграцией; в проде профилей ещё нет.
4. **DTO** (`Application/Dtos`):
   ```csharp
   public record SaveProfileRequest(
       [Required, MaxLength(50)] string Name,
       [Required, MaxLength(50)] string LastName,
       [MaxLength(50)] string? MiddleName,
       [Required] DateOnly BirthDate,
       [Required] Gender Gender,
       [Required] LookingFor LookingFor,
       [Required] Guid CityId,
       [MaxLength(500)] string? Bio,
       List<string>? Interests);

   public record ProfileDto(Guid Id, string Name, string LastName, string? MiddleName,
       DateOnly BirthDate, int Age, Gender Gender, LookingFor LookingFor,
       CityDto City, string? Bio, IReadOnlyList<string> Interests);
   ```
   Один и тот же `SaveProfileRequest` используется для создания и для редактирования. Чтобы enum'ы в JSON были строками (`"male"`), в Host в `AddControllers().AddJsonOptions(...)` добавить `JsonStringEnumConverter(JsonNamingPolicy.CamelCase)` — согласовать с Даней, это влияет на весь API.
5. **Сервис** `IProfileService` / `ProfileService`:
   - `CreateAsync(Guid userId, SaveProfileRequest request, ct)` — если у пользователя уже есть профиль → `ConflictException("Профиль уже создан.")`; если города нет → `ValidationException("Город не найден.")`; иначе создать, сохранить, вернуть `ProfileDto`;
   - `GetMyAsync(Guid userId, ct)` — нет профиля → `NotFoundException("Профиль не найден. Сначала заполните профиль.")`;
   - `UpdateAsync(Guid userId, SaveProfileRequest request, ct)` — ищет профиль **по userId** (поэтому чужой изменить нельзя в принципе), вызывает `profile.Update(...)`.
   - `Age` считается в сервисе: `profile.GetAge(DateOnly.FromDateTime(DateTime.UtcNow))`, `City` — подгрузить `CityDto`.
6. **Контроллер** `Controllers/ProfilesController.cs`, `[Route("api/profiles")]`, `[Authorize]`:
   - `POST api/profiles/me` → `201 ProfileDto` (`CreatedAtAction(nameof(GetMeAsync), ...)`), 400, 409;
   - `GET api/profiles/me` → `200 ProfileDto`, 404;
   - `PUT api/profiles/me` → `200 ProfileDto`, 400, 404.

   Пример тела запроса:
   ```json
   { "name": "Анна", "lastName": "Иванова", "middleName": null, "birthDate": "2001-04-15",
     "gender": "female", "lookingFor": "male", "cityId": "…", "bio": "Люблю горы", "interests": ["походы", "кино"] }
   ```
7. Зарегистрировать `IProfileService` и `ICityService` в `AddProfilesModule`.

**Тесты** (`ProfileServiceTests.cs`, `ProfileTests.cs`):
- `CreateAsync_ValidRequest_SavesProfile`;
- `CreateAsync_ProfileAlreadyExists_ThrowsConflictException`;
- `CreateAsync_UnknownCity_ThrowsValidationException`;
- `Constructor_Under18_ThrowsValidationException`;
- `GetAge_BirthdayNotYetThisYear_ReturnsAgeMinusOne`;
- `UpdateAsync_NoProfile_ThrowsNotFoundException`;
- тест маппинга `ProfilesMappingProfileTests` по-прежнему зелёный.

**Критерий готовности:**
- [ ] в Swagger: регистрация → `POST api/profiles/me` → `POST api/profiles/me/photos` проходит без 404;
- [ ] повторный `POST api/profiles/me` → 409, возраст 17 лет → 400, неизвестный `cityId` → 400;
- [ ] `PUT api/profiles/me` меняет данные, `GET api/profiles/me` возвращает новые;
- [ ] все тесты выше проходят.

---

### PROF-4. Данные рождения

**Исполнитель:**
**Зависит от:** PROF-3

**Описание задания:**
Закрывает user story «Указать время и место рождения».

1. **Domain:**
   - enum `TimeAccuracy { Exact, Approximate, Unknown }`;
   - `BirthData.cs`:
     ```csharp
     public Guid Id { get; private set; }
     public Guid ProfileId { get; private set; }
     public TimeOnly? BirthTime { get; private set; }      // null, если время неизвестно
     public TimeAccuracy TimeAccuracy { get; private set; }
     public Guid BirthCityId { get; private set; }
     public double Latitude { get; private set; }          // копия из города на момент сохранения
     public double Longitude { get; private set; }
     public string TimezoneId { get; private set; }
     public bool HideBirthTime { get; private set; }
     public DateTime UpdatedAt { get; private set; }
     ```
   - конструктор и метод `Update(...)` принимают `City birthCity` и копируют из него координаты и timezone. Правило: если `TimeAccuracy == Unknown`, то `BirthTime` принудительно `null`; если `Exact` или `Approximate`, а `BirthTime == null` → `ValidationException("Укажите время рождения или выберите «не знаю».")`. `UpdatedAt = DateTime.UtcNow` при каждом изменении.
2. **Конфигурация** `BirthDataConfiguration`: `ToTable("birth_data")`, уникальный индекс по `ProfileId` (одна запись на профиль), FK на `profiles` и `cities`, enum строкой.
3. **Миграция** `AddBirthData`.
4. **DTO:**
   ```csharp
   public record SaveBirthDataRequest(TimeOnly? BirthTime, [Required] TimeAccuracy TimeAccuracy,
       [Required] Guid BirthCityId, bool HideBirthTime);

   public record BirthDataDto(TimeOnly? BirthTime, TimeAccuracy TimeAccuracy, CityDto BirthCity, bool HideBirthTime);
   ```
   Координаты и timezone клиент не присылает и не получает.
5. **Сервис** `IBirthDataService` / `BirthDataService`:
   - `SaveAsync(Guid userId, SaveBirthDataRequest request, ct)` — нет профиля → 404; нет города → 400; если записи ещё нет — создать, иначе `Update`. Один метод на создание и изменение (upsert), поэтому `PUT`.
   - `GetMyAsync(Guid userId, ct)` — нет профиля или данных → 404.
6. **Контроллер** — в `ProfilesController`:
   - `PUT api/profiles/me/birth-data` → `200 BirthDataDto`, 400, 404;
   - `GET api/profiles/me/birth-data` → `200 BirthDataDto`, 404.

   Пример тела: `{ "birthTime": "14:30", "timeAccuracy": "exact", "birthCityId": "…", "hideBirthTime": true }`.

**Тесты** (`BirthDataServiceTests.cs`, `BirthDataTests.cs`):
- `SaveAsync_FirstTime_CreatesBirthDataWithCityCoordinates`;
- `SaveAsync_SecondTime_UpdatesAndChangesUpdatedAt`;
- `SaveAsync_NoProfile_ThrowsNotFoundException`;
- `Constructor_UnknownAccuracy_ClearsBirthTime`;
- `Constructor_ExactWithoutTime_ThrowsValidationException`.

**Критерий готовности:**
- [ ] в Swagger: `PUT` → `GET` возвращает сохранённые данные, координаты в ответ не попадают;
- [ ] в БД у `birth_data` заполнены `latitude`, `longitude`, `timezone_id` из выбранного города;
- [ ] `updated_at` меняется при каждом `PUT`;
- [ ] все тесты выше проходят.

---

### PROF-5. Чужой профиль

**Исполнитель:**
**Зависит от:** PROF-4

**Описание задания:**
Закрывает user story «Открыть профиль собеседника». По решению от 2026-11-16 его может смотреть любой авторизованный пользователь, из ленты и из чата одинаково.

1. **DTO** — отдельный, чтобы скрытые поля не утекли случайно через общий маппинг:
   ```csharp
   public record PublicProfileDto(
       Guid ProfileId, Guid UserId, string Name, int Age, Gender Gender, CityDto City,
       string? Bio, IReadOnlyList<string> Interests, IReadOnlyList<ProfilePhotoDto> Photos,
       PublicBirthDataDto? BirthData);

   public record PublicBirthDataDto(CityDto BirthCity, TimeOnly? BirthTime);
   ```
   В нём нет фамилии, отчества и точной даты рождения: только имя и возраст.
2. **Сервис** `ProfileService.GetPublicAsync(Guid profileId, ct)`:
   - профиля нет → `NotFoundException`;
   - фото — через уже существующую логику `ProfilePhotoService` (presigned URL);
   - `BirthTime` = `birthData.HideBirthTime ? null : birthData.BirthTime`. Эту проверку держать **в сервисе**, а не в AutoMapper-профиле.
3. **Контроллер:** `GET api/profiles/{profileId:guid}` → `200 PublicProfileDto`, 404. Маршрут не должен конфликтовать с `GET api/profiles/me` (у `me` нет `guid`, поэтому ок, но проверить в Swagger).

**Тесты:**
- `GetPublicAsync_HiddenBirthTime_ReturnsNullTime`;
- `GetPublicAsync_VisibleBirthTime_ReturnsTime`;
- `GetPublicAsync_NoBirthData_ReturnsNullBirthData`;
- `GetPublicAsync_UnknownProfile_ThrowsNotFoundException`.

**Критерий готовности:**
- [ ] под вторым пользователем в Swagger виден профиль первого с фото;
- [ ] при `hideBirthTime = true` в JSON `birthTime: null`, фамилии и даты рождения в ответе нет;
- [ ] все тесты выше проходят.

---

### PROF-6. Contracts для других модулей

**Исполнитель:**
**Зависит от:** PROF-4; сигнатуры согласовать с авторами Astrology, Matching и с Даней (Chat)

**Описание задания:**
Другие модули не видят Domain и DbContext Profiles — им нужен публичный интерфейс. Как оформлять — [guide-backend.md](guide-backend.md#8-contracts-публичный-api-модуля).

1. `Application/Contracts/IProfilesModuleApi.cs`:
   ```csharp
   public interface IProfilesModuleApi
   {
       /// Для Astrology. Полные данные, даже если время скрыто: вызов внутренний. null — данных рождения нет.
       Task<BirthDataForCalculation?> GetBirthDataAsync(Guid userId, CancellationToken ct);

       /// Для списков мэтчей и чатов: имя, возраст, главное фото. Пачкой.
       Task<IReadOnlyDictionary<Guid, ProfileSummary>> GetProfileSummariesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);

       /// Для ленты: всё, что нужно в карточке кандидата. Пачкой.
       Task<IReadOnlyDictionary<Guid, CandidateCard>> GetCandidateCardsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);

       /// Для ленты: userId подходящих кандидатов. Порядок не важен, исключения передаёт Matching.
       Task<IReadOnlyList<Guid>> FindCandidateUserIdsAsync(CandidateFilter filter, CancellationToken ct);
   }
   ```
2. DTO в той же папке:
   ```csharp
   public record BirthDataForCalculation(Guid BirthDataId, DateOnly BirthDate, TimeOnly? BirthTime,
       TimeAccuracy TimeAccuracy, double Latitude, double Longitude, string TimezoneId,
       bool HideBirthTime, DateTime UpdatedAt);

   public record ProfileSummary(Guid UserId, Guid ProfileId, string Name, int Age, string? MainPhotoUrl);

   public record CandidateCard(Guid UserId, Guid ProfileId, string Name, int Age, string? Bio,
       IReadOnlyList<string> PhotoUrls, double CityLatitude, double CityLongitude, string CityName);

   public record CandidateFilter(Guid ForUserId, IReadOnlyCollection<Guid> ExcludeUserIds, int Limit);
   ```
   `TimeAccuracy` — enum из Domain Profiles; чтобы не тянуть Domain наружу, сделайте в `Contracts` свою копию enum или передавайте строку. Решите и запишите.
3. Логика `FindCandidateUserIdsAsync`:
   - взять профиль `ForUserId` (нет профиля → пустой список);
   - кандидат подходит, если **оба** условия:
     - пол кандидата подходит текущему: `me.LookingFor == Any` или `candidate.Gender` совпадает с `me.LookingFor`;
     - текущий подходит кандидату: `candidate.LookingFor == Any` или `me.Gender` совпадает с `candidate.LookingFor`;
   - исключить самого себя и всех из `ExcludeUserIds`;
   - только кандидаты, у которых есть хотя бы одно фото (пустые карточки в ленте не нужны);
   - `Take(Limit)`.
4. Реализация `Infrastructure/Contracts/ProfilesModuleApi.cs`, регистрация в `AddProfilesModule`: `services.AddScoped<IProfilesModuleApi, ProfilesModuleApi>();`
5. Для URL фото переиспользовать `IPhotoStorage` (presigned URL), как в `ProfilePhotoService`.

**Тесты** (`ProfilesModuleApiTests.cs`):
- `FindCandidateUserIdsAsync_WomanLooksForMen_ReturnsOnlyMenLookingForWomenOrAny`;
- `FindCandidateUserIdsAsync_ExcludesSelfAndExcludedIds`;
- `FindCandidateUserIdsAsync_CandidateWithoutPhotos_NotReturned`;
- `GetProfileSummariesAsync_SeveralUsers_ReturnsAllInOneCall`;
- `GetBirthDataAsync_HiddenTime_StillReturnsTime`.

**Критерий готовности:**
- [ ] интерфейс и DTO лежат в `Application/Contracts`, реализация зарегистрирована;
- [ ] авторы Astrology, Matching и Chat подтвердили сигнатуры (в чате или в PR);
- [ ] все тесты выше проходят.
