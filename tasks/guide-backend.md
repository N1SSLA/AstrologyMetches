# Инструкция для бэкенда: как сделать модуль, сущность, эндпоинт и тест

Задачи ссылаются сюда, чтобы не повторять одни и те же шаги. Образец во всех случаях — модуль **Users**: `backend/dotnet/Modules/Users`.
Все команды — из корня репозитория.

---

## 1. Новый модуль (на примере `Matching`)

**1.1. Создать три проекта и тест-проект**

```
dotnet new classlib -o backend/dotnet/Modules/Matching/AstrologyMatches.Matching.Domain
dotnet new classlib -o backend/dotnet/Modules/Matching/AstrologyMatches.Matching.Application
dotnet new classlib -o backend/dotnet/Modules/Matching/AstrologyMatches.Matching.Infrastructure
dotnet new xunit    -o backend/dotnet/tests/AstrologyMatches.Matching.Tests
```

- Удалить сгенерированные `Class1.cs` и `UnitTest1.cs`.
- Из `.csproj` убрать `<TargetFramework>`, `<Nullable>`, `<ImplicitUsings>`: они уже заданы в `backend/dotnet/Directory.Build.props`.
- Добавить проекты в `backend/dotnet/AstrologyMatches.slnx`, в папки `/Modules/Matching/` и `/tests/`, как сделано для Users.

**1.2. Ссылки между проектами** (скопируйте из соответствующих `.csproj` модуля Users)

| Проект | ProjectReference | PackageReference |
|---|---|---|
| `Matching.Domain` | `Shared` | — |
| `Matching.Application` | `Matching.Domain`, а также `*.Application` других модулей, чьи `Contracts/` нужны | `AutoMapper 16.3.0`, `Microsoft.EntityFrameworkCore 10.0.13` |
| `Matching.Infrastructure` | `Matching.Application`; `<FrameworkReference Include="Microsoft.AspNetCore.App" />` | `Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3`, `EFCore.NamingConventions 10.0.1` |
| `Matching.Tests` | `Matching.Infrastructure` | как в `AstrologyMatches.Users.Tests.csproj` |
| `Host/AstrologyMatches.Api` | добавить `Matching.Infrastructure` | — |

Версии пакетов берите те же, что уже есть в решении. Новый пакет — только после объяснения команде (правило `AGENTS.md`).

**1.3. Структура папок**

```
AstrologyMatches.Matching.Domain/
  Swipe.cs, Match.cs, SwipeDecision.cs ...      сущности и enum'ы
AstrologyMatches.Matching.Application/
  IMatchingDbContext.cs                         DbSet'ы + SaveChangesAsync
  MatchingMappingProfile.cs                     AutoMapper
  Dtos/                                         record'ы запросов и ответов
  Services/IFeedService.cs, FeedService.cs ...
  Contracts/IMatchingModuleApi.cs + DTO         публичный API модуля для других модулей
AstrologyMatches.Matching.Infrastructure/
  MatchingModule.cs                             AddMatchingModule(...)
  Contracts/MatchingModuleApi.cs                реализация IMatchingModuleApi
  Controllers/MatchingController.cs
  Persistence/MatchingDbContext.cs
  Persistence/SwipeConfiguration.cs ...
  Persistence/Migrations/
```

**1.4. DbContext** — копия `UsersDbContext` с другой схемой:
- `public const string SchemaName = "matching";`
- в `OnModelCreating`: `modelBuilder.HasDefaultSchema(SchemaName);` и `ApplyConfiguration(...)` для каждой сущности.

**1.5. `AddMatchingModule`** — копия `UsersModule.AddUsersModule`:
- `AddDbContext<MatchingDbContext>` с `MigrationsHistoryTable("__ef_migrations_history", MatchingDbContext.SchemaName)` и `UseSnakeCaseNamingConvention()`;
- `services.AddScoped<IMatchingDbContext>(provider => provider.GetRequiredService<MatchingDbContext>());`
- все сервисы и `IMatchingModuleApi` — `AddScoped`;
- `services.AddAutoMapper(config => config.AddProfile<MatchingMappingProfile>());`

**1.6. Подключить в Host** — в `Program.cs` рядом с остальными: `builder.Services.AddMatchingModule(builder.Configuration);`

**1.7. Проверить:** `dotnet build backend/dotnet`, затем запустить API и открыть Swagger: контроллер модуля должен появиться.

---

## 2. Сущность Domain

Правила (смотрите `User.cs`, `ProfilePhoto.cs`):
- свойства с `private set`, менять состояние — только методами сущности (`Unmatch(...)`, `MarkAsRead(...)`);
- пустой `private` конструктор для EF Core и публичный конструктор, который проверяет входные данные и задаёт `Id = Guid.NewGuid()`;
- нарушение бизнес-правила → `throw new ValidationException("Понятное сообщение")` из `AstrologyMatches.Shared.Exceptions`;
- моменты времени — `DateTime` в UTC (`DateTime.UtcNow`), дата рождения — `DateOnly`, время — `TimeOnly`;
- enum в БД храним строкой: `builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);`
- навигационных свойств на сущности других модулей нет, только `Guid`.

## 3. Конфигурация EF (`Persistence/<Entity>Configuration.cs`)

Образец — `UserConfiguration.cs`:
- `builder.ToTable("swipes");`
- `builder.HasKey(x => x.Id); builder.Property(x => x.Id).ValueGeneratedNever();`
- длины строк — `HasMaxLength`, обязательность — `IsRequired()`;
- индексы — `HasIndex(...)`, уникальные — `.IsUnique()`;
- FK только внутри своей схемы (например, `messages.chat_id → chats.id`), на чужие схемы FK не делаем.

## 4. Миграция

```
dotnet ef migrations add InitialMatching --context MatchingDbContext --project backend/dotnet/Modules/Matching/AstrologyMatches.Matching.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api --output-dir Persistence/Migrations
dotnet ef database update --context MatchingDbContext --project backend/dotnet/Modules/Matching/AstrologyMatches.Matching.Infrastructure --startup-project backend/dotnet/Host/AstrologyMatches.Api
```

- Имя миграции — что она делает: `InitialMatching`, `AddProfileFields`, `AddCities`.
- Сгенерированный файл просмотрите глазами (таблицы, колонки, индексы), но руками без причины не правьте.
- Проверьте на чистой БД: удалите схему (`DROP SCHEMA matching CASCADE;`) и выполните `database update` ещё раз.
- Добавьте команду `database update` для нового контекста в раздел «Команды» `AGENTS.md` и в `backend/dotnet/README.md`.

## 5. Сервис Application

- Интерфейс `IFeedService` и класс `FeedService` в `Application/Services`.
- Зависимости через конструктор: `IMatchingDbContext`, `IMapper`, `ILogger<FeedService>`, контракты других модулей.
- Первый параметр — `Guid userId` текущего пользователя, последний — `CancellationToken cancellationToken`.
- Все методы с I/O — `async`, имя заканчивается на `Async`.
- Проверка «это моё?» — в сервисе: чужое → `ForbiddenException` (или `NotFoundException`, если нельзя выдавать сам факт существования).
- Пароли, токены и персональные данные в лог не пишем.

## 6. DTO

- `record` в `Application/Dtos`. У запросов — DataAnnotations: `[Required]`, `[MaxLength]`, `[Range]`.
- `<summary>` на русском в 1–2 строки на каждый DTO.
- Маппинг сущность → DTO — `CreateMap<Swipe, SwipeDto>()` в `MatchingMappingProfile`. Если поле надо вычислять (возраст, расстояние), посчитайте его в сервисе, а не в `ForMember`.

## 7. Контроллер (`Infrastructure/Controllers`)

Образец — `UsersController.cs`:
- `[ApiController]`, `[Authorize]`, `[Route("api/matching")]`;
- действие: принять запрос → вызвать сервис с `User.GetUserId()` → вернуть `Ok(...)`, `CreatedAtAction(...)` или `NoContent()`;
- имя действия с `Async`: `GetFeedAsync`;
- `[ProducesResponseType]` на каждый код: 200/201/204, 400 (`ValidationProblemDetails`), 401, 403/404/409 (`ProblemDetails`);
- `try/catch` ради статус-кодов не пишем: исключение превратит в ответ `ExceptionHandlingMiddleware`.

## 8. Contracts (публичный API модуля)

- Интерфейс в `Application/Contracts/IMatchingModuleApi.cs`, DTO рядом в `Application/Contracts/`.
- Реализация — `Infrastructure/Contracts/MatchingModuleApi.cs`, регистрируется в `AddMatchingModule`.
- Другие модули видят **только** папку `Contracts/`: не используйте снаружи сущности Domain и DbContext.
- Методы «пачкой» (`IReadOnlyCollection<Guid> userIds` на входе, словарь или список на выходе), чтобы не было запроса в цикле (N+1).
- Сигнатуры согласуйте с теми, кто будет вызывать, до того как писать реализацию.

## 9. Тесты

Образец — `tests/AstrologyMatches.Users.Tests/UserServiceTests.cs`:
- имя теста: `Метод_Условие_Результат`, например `SwipeAsync_MutualLike_CreatesMatch`;
- DbContext — EF Core InMemory с новой БД на каждый тест: `UseInMemoryDatabase(Guid.NewGuid().ToString())`;
- контракты других модулей, AstroService, MinIO и JWT — через `Mock<...>` (Moq);
- исключение проверяем `await Assert.ThrowsAsync<ConflictException>(() => ...)`;
- тест маппинга — как `UsersMappingProfileTests`: `new MapperConfiguration(config => config.AddProfile<MatchingMappingProfile>(), NullLoggerFactory.Instance).AssertConfigurationIsValid();`

## 10. Перед PR

- [ ] `dotnet build backend/dotnet` — без ошибок и предупреждений;
- [ ] `dotnet test backend/dotnet` — все зелёные;
- [ ] API запускается (`dotnet run --project backend/dotnet/Host/AstrologyMatches.Api --launch-profile http`), новые эндпоинты проверены в Swagger через кнопку Authorize;
- [ ] миграция применяется на чистую БД;
- [ ] принятые решения записаны в `notes/architecture.md`;
- [ ] коммиты на русском, заголовок с глагола в инфинитиве; PR — в `develop`.
