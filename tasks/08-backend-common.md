# Бэкенд: общее

Задачи, которые не относятся к одному модулю: Host (`backend/dotnet/Host/AstrologyMatches.Api`), Shared, документация.

---

### COM-1. CORS для локальной разработки фронта

**Исполнитель:** Даня
**Зависит от:** —

**Описание задания:**
Фронт при разработке крутится на `http://localhost:5173` (Vite), API — на `http://localhost:5198`. Это разные origin, и без CORS браузер заблокирует запросы.

1. Новый файл `Host/AstrologyMatches.Api/Extensions/CorsExtensions.cs`:
   ```csharp
   public const string PolicyName = "WebUI";

   public static IServiceCollection AddWebUiCors(this IServiceCollection services, IConfiguration configuration)
   {
       string[] origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
       services.AddCors(options => options.AddPolicy(PolicyName, policy => policy
           .WithOrigins(origins)
           .AllowAnyHeader()
           .AllowAnyMethod()
           .AllowCredentials()));   // нужно SignalR
       return services;
   }
   ```
2. `appsettings.Development.json`: `"Cors": { "AllowedOrigins": [ "http://localhost:5173" ] }`. В `appsettings.json` — пустой массив: в проде фронт и API на одном адресе через nginx (DEV-5).
3. `Program.cs`: `builder.Services.AddWebUiCors(builder.Configuration);` и `app.UseCors(CorsExtensions.PolicyName);` — **после** `UseRouting` (если есть) и **до** `UseAuthentication`.

**Критерий готовности:**
- [ ] с `http://localhost:5173` запрос `fetch('http://localhost:5198/api/users/login', ...)` проходит, в ответе есть `Access-Control-Allow-Origin: http://localhost:5173`;
- [ ] с другого origin (например, `http://localhost:3000`) браузер запрос блокирует;
- [ ] `AllowAnyOrigin` не используется (он несовместим с `AllowCredentials`).

---

### COM-2. JWT для SignalR

**Исполнитель:** Даня
**Зависит от:** —

**Описание задания:**
WebSocket не умеет передавать заголовок `Authorization`, поэтому клиент SignalR кладёт токен в query: `/hubs/chat?access_token=…`. Сейчас `JwtAuthenticationExtensions` его не читает.

1. В `Host/.../Extensions/JwtAuthenticationExtensions.cs` внутри `AddJwtBearer(options => ...)` добавить:
   ```csharp
   options.Events = new JwtBearerEvents
   {
       OnMessageReceived = context =>
       {
           // WebSocket не передаёт заголовок Authorization, поэтому для хабов токен приходит в query
           string? accessToken = context.Request.Query["access_token"];
           if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
           {
               context.Token = accessToken;
           }
           return Task.CompletedTask;
       }
   };
   ```
2. Логи: проверить, что ни одно логирование запросов не пишет query-строку целиком. Сейчас `ExceptionHandlingMiddleware` пишет только `Path` — это безопасно; если кто-то включит `UseHttpLogging`, query нужно исключить.
3. `UseHttpsRedirection`: в контейнере api слушает только http (`ASPNETCORE_URLS=http://+:8080`), https обрабатывает cloudflared. Проверить на стенде, что редирект не ломает запросы (в логах предупреждение «Failed to determine the https port» — значит редиректа нет, это нормально). Если мешает — включать `UseHttpsRedirection` только в Development.
4. Для проверки до появления ChatHub можно временно смапить пустой тестовый хаб — не коммитить его.

**Критерий готовности:**
- [ ] клиент с токеном в `access_token` подключается к хабу, без токена — 401;
- [ ] обычные REST-запросы с токеном в query (а не в заголовке) по-прежнему отвечают 401;
- [ ] в логах нет значения токена.

---

### COM-3. Удалённый аккаунт

**Исполнитель:** Даня + авторы модулей
**Зависит от:** DEC-6, MATCH-5

**Описание задания:**
Сейчас `DELETE api/users/me` помечает пользователя `Deleted`, но его профиль остаётся в ленте, мэтчи и чаты живы, а JWT работает до истечения. Ниже — шаги для варианта 2 из DEC-6 («модули фильтруют сами + проверка статуса в JWT»); при другом решении задачу переписать.

1. **Users:** создать `Users.Application/Contracts/IUsersModuleApi` с методом `Task<IReadOnlySet<Guid>> GetDeletedUserIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct)`, реализация в `Users.Infrastructure`.
2. **JWT:** в `JwtBearerEvents.OnTokenValidated` (Host) проверять, что пользователь `Active`; если нет — `context.Fail("Аккаунт удалён.")`. Это запрос в БД на каждый запрос — допустимо для учебного проекта; если станет медленно, кешировать на минуту.
3. **Profiles:** `FindCandidateUserIdsAsync`, `GetProfileSummariesAsync`, `GetCandidateCardsAsync`, `GetPublicAsync` — исключать удалённых (через `IUsersModuleApi`). Альтернатива проще — при удалении аккаунта Users ничего не вызывает, а Profiles получает флаг `IsHidden`; решается в DEC-6.
4. **Matching / Chat:** мэтчи с удалённым партнёром не показывать (они пропадут сами, если `GetProfileSummariesAsync` не вернёт партнёра — проверить, что код это переживает).
5. Проверить, что нет цикла зависимостей: Profiles → Users допустимо (Users ни от кого не зависит).

**Тесты:** по одному в каждом затронутом модуле, например:
- `FindCandidateUserIdsAsync_DeletedUser_NotReturned`;
- `GetMyMatchesAsync_PartnerDeleted_MatchSkipped`;
- `GetChatsAsync_PartnerDeleted_ChatSkipped`.

**Критерий готовности:**
- [ ] вручную: удалили аккаунт → старый токен получает 401, человек пропал из ленты, мэтчей и чатов второго пользователя;
- [ ] тесты выше проходят.

---

### COM-4. Описание API для фронта

**Исполнитель:** Даня
**Зависит от:** выполняется по мере готовности модулей

**Описание задания:**
Фронтенд пишет типы руками по DTO бэкенда (`src/types/`), поэтому описание API должно быть полным и актуальным.

1. Пройти все контроллеры:
   - у каждого действия `[ProducesResponseType]` на все коды, включая 401 и 503 (для Astrology);
   - `<summary>` на действиях и DTO, `<example>` в XML-комментариях для неочевидных полей (формат даты, enum'ы).
2. Проверить, что enum'ы в Swagger показаны строками (после `JsonStringEnumConverter` из PROF-3).
3. Выбрать способ, как фронт получает описание (согласовать с фронтендом и devops):
   - **а)** `swagger.json` в репозитории: команда `dotnet swagger tofile` (пакет `Swashbuckle.AspNetCore.Cli` как локальный инструмент — новая зависимость, объяснить) или скачать `http://localhost:5198/swagger/v1/swagger.json` вручную и закоммитить в `docs/api/swagger.json`;
   - **б)** Swagger на тестовом стенде под базовой авторизацией nginx.
4. В `backend/dotnet/README.md` раздел «API для фронта»:
   - поток авторизации: `POST api/users/register` или `login` → `accessToken` → заголовок `Authorization: Bearer <token>` → при 401 токен истёк, нужно войти заново;
   - SignalR: адреса хабов (`/hubs/chat`, `/hubs/notifications`), токен в `access_token`, методы (`JoinChatAsync`, `SendMessageAsync`) и события (`MessageReceived`, `NotificationReceived`, `ChatClosed`) с форматом данных;
   - формат ошибок `ProblemDetails` (`title`, `detail`, `status`, для 400 — `errors` по полям);
   - фото: `url` живёт 60 минут, после — заново запросить список.

**Критерий готовности:**
- [ ] фронтенд подтвердил, что смог написать типы в `src/types/` без вопросов бэкенду;
- [ ] в README есть разделы про авторизацию, SignalR, ошибки и фото;
- [ ] Swagger открывается без ошибок генерации на всех модулях.

---

### COM-5. Обновить план и заметки

**Исполнитель:** Даня
**Зависит от:** —

**Описание задания:**
1. `notes/backend_plan.md`, раздел «Статус»: сейчас там написано, что Users «не закоммичен», а этапы 2–8 не начаты. Обновить:
   - этап 1 (Users) — готов, закоммичен (`84c4fb8`);
   - этап 3 (фото в MinIO) — готов (`fda164b`);
   - этап 2 (Profiles) — только каркас; ссылка на `tasks/03-backend-profiles.md`;
   - «Внешние зависимости»: docker-compose и CI от devops появились; что ещё не так — DEV-1…DEV-3.
2. После каждой закрытой задачи из `00-decisions.md`: строка в `notes/architecture.md` в формате «(дата) что решили, почему, что отклонили». Если решение меняет правила для всей команды — перенести правило в `AGENTS.md` (без ссылки на `notes/`).
3. Если в ходе задач поменялась схема БД — напомнить автору обновить `notes/db_scheme.drawio` и `png`.

**Критерий готовности:**
- [ ] статус в `backend_plan.md` совпадает с тем, что есть в `develop`;
- [ ] каждое закрытое DEC-решение есть в `notes/architecture.md`, общие правила — в `AGENTS.md`.
