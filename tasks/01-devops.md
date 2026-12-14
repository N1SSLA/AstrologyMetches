# DevOps: Docker, CI/CD, деплой

Зона devops-участника: `.github/workflows/docker-test.yml`, `DockerConf/` (Dockerfile, nginx.conf), `docker-compose.yml`, сервер с self-hosted runner.
Сейчас всё это лежит в `main` / `develop` (коммит `458f634`).

---

### DEV-1. Применять миграции БД при деплое

**Исполнитель:** devops (+ Даня для обсуждения)
**Зависит от:** —

**Описание задания:**
Сейчас миграции нигде не применяются: в Docker база пустая, и первый же `POST api/users/register` падает с 500 («relation users.users does not exist»). У каждого модуля свой DbContext и своя таблица истории миграций, поэтому применять нужно для каждого контекста: сейчас это `UsersDbContext` и `ProfilesDbContext`, потом добавятся `AstrologyDbContext`, `MatchingDbContext`, `ChatDbContext`, `NotificationsDbContext`.

Рекомендуемый вариант — **EF migration bundle** (исполняемый файл, который применяет миграции):
1. В `DockerConf/Dockerfile`, в стадии `build`, после `dotnet publish` собрать bundle на каждый контекст:
   ```dockerfile
   RUN dotnet tool restore
   RUN dotnet ef migrations bundle --context UsersDbContext \
         --project backend/dotnet/Modules/Users/AstrologyMatches.Users.Infrastructure \
         --startup-project backend/dotnet/Host/AstrologyMatches.Api \
         -o /app/migrations/users-bundle --self-contained -r linux-x64
   # то же для ProfilesDbContext и следующих контекстов
   ```
   и скопировать `/app/migrations` в финальный образ.
2. В `docker-compose.yml` добавить одноразовый сервис:
   ```yaml
   migrate:
     image: ${API_IMAGE:-astrology-api:latest}
     depends_on: { postgres: { condition: service_healthy } }
     entrypoint: ["/bin/sh", "-c", "for b in /app/migrations/*-bundle; do $$b --connection \"$$ConnectionStrings__Database\" || exit 1; done"]
     environment:
       ConnectionStrings__Database: "Host=postgres;…"   # как у api
     networks: [astro-net]
     restart: "no"
   ```
   а у `api` — `depends_on: migrate: condition: service_completed_successfully`.
3. Когда в проекте появляется новый DbContext, его bundle нужно добавить в Dockerfile — записать это в README и в «Перед PR» в `tasks/guide-backend.md`.

Альтернатива (проще, но хуже): вызвать `Database.MigrateAsync()` для всех контекстов при старте API. Минус — при нескольких экземплярах api они начнут мигрировать одновременно, и схему меняет само приложение без контроля. Решение принять вместе с бэкендом и записать в `notes/architecture.md`.

**Критерий готовности:**
- [ ] после `docker compose down -v && docker compose up -d` (чистый volume) в БД есть схемы `users` и `profiles` со всеми таблицами, регистрация работает;
- [ ] новая миграция, влитая в `main`, после деплоя применяется без ручных действий;
- [ ] если миграция упала, api не стартует (видно в `docker compose ps`);
- [ ] способ описан в `backend/dotnet/README.md`.

---

### DEV-2. MinIO доступен из браузера

**Исполнитель:** devops
**Зависит от:** —

**Описание задания:**
API отдаёт фото как presigned URL — ссылку прямо на MinIO, подписанную на адрес `Minio:Endpoint`. Сейчас в compose `Minio__Endpoint: minio:9000`, а имя `minio` существует только внутри docker-сети: браузер такую ссылку не откроет. Подпись привязана к хосту, поэтому просто заменить хост в ссылке на фронте нельзя.

1. Выдать MinIO публичный адрес, например `media.<домен>` через cloudflared (ingress-правило на `http://minio:9000`).
2. В compose для api: `Minio__Endpoint: media.<домен>`, `Minio__UseSsl: "true"` (снаружи https).
3. Проверить, что api при этом может сам ходить в MinIO по этому адресу (загрузка фото идёт через тот же клиент). Если изнутри сети публичный адрес недоступен — обсудить с Даней второй адрес только для подписи ссылок (`Minio:PublicEndpoint`); это изменение кода в Profiles.Infrastructure, отдельная задача.
4. Порты `9000`/`9001` наружу сервера не публиковать (консоль MinIO не должна быть доступна из интернета); если консоль нужна — только через SSH-туннель.

**Критерий готовности:**
- [ ] на стенде: загрузить фото через Swagger или фронт → ссылка из `GET api/profiles/me/photos` открывает картинку в браузере;
- [ ] консоль MinIO из интернета недоступна.

---

### DEV-3. Зафиксировать версии Docker-образов

**Исполнитель:** devops
**Зависит от:** —

**Описание задания:**
Правило из `AGENTS.md`: образ указываем только с точной версией (`postgres:17.11`) или по digest (`image@sha256:...`), без `latest` и плавающих тегов. Сейчас правило нарушают:

| Где | Сейчас | Что сделать |
|---|---|---|
| compose, minio | `pgsty/minio:latest` | договорились о `cgr.dev/chainguard/minio@sha256:9158c67a…` (полный digest в `backend/dotnet/README.md`); если берём другой образ — объяснить почему и обновить README |
| compose, cloudflared | `cloudflare/cloudflared:latest` | конкретная версия, например `cloudflare/cloudflared:2026.x.y` |
| compose, frontend | `nginx:alpine` | `nginx:1.xx.y-alpine` |
| Dockerfile | `dotnet/sdk:10.0`, `dotnet/aspnet:10.0` | `10.0.x` с патч-версией |
| workflow | `actions/checkout@v4` и др. | можно оставить мажорную версию у официальных actions, но лучше закрепить по SHA коммита |
| workflow, Check Nginx | `nginx:alpine` | та же версия, что в compose |

Как узнать digest: `docker pull <образ>:<тег>` → `docker inspect --format='{{index .RepoDigests 0}}' <образ>:<тег>`.

**Критерий готовности:**
- [ ] `grep -nE ':latest|:alpine"?$' docker-compose.yml DockerConf/* .github/workflows/*` ничего не находит;
- [ ] список образов и версий в `backend/dotnet/README.md` совпадает с compose.

---

### DEV-4. AstroService в compose и CI

**Исполнитель:** devops + Никита
**Зависит от:** ASVC-6

**Описание задания:**
1. В `docker-compose.yml`:
   ```yaml
   astro:
     image: ${ASTRO_IMAGE:-astrology-astro:<версия>}
     build: { context: src/AstroService }
     restart: unless-stopped
     healthcheck:
       test: ["CMD", "curl", "-f", "http://localhost:<порт>/health"]
       interval: 10s
     networks: [astro-net]
     # ports не публикуем: сервис нужен только api
   ```
   Порт и переменные — от Никиты (ASVC-6).
2. У `api`: `depends_on: astro: condition: service_healthy` и переменные `AstroService__BaseUrl: http://astro:<порт>`, `AstroService__UseFake: "false"`.
3. В workflow новая job `astro-test`: `actions/setup-python` (версия как в Dockerfile сервиса) → `pip install -r src/AstroService/requirements.txt` → `pytest src/AstroService`.
4. В `docker-push` — сборка и публикация образа `ghcr.io/<repo>/astro`, в `deploy` — `docker compose pull astro`.

**Критерий готовности:**
- [ ] `docker compose up -d` поднимает `astro`, `docker compose ps` показывает его `healthy`;
- [ ] из контейнера api `curl http://astro:<порт>/health` отвечает 200, снаружи сервера порт закрыт;
- [ ] PR с упавшим `pytest` не проходит CI.

---

### DEV-5. Сборка фронта и проксирование API

**Исполнитель:** devops
**Зависит от:** DEC-7, WEB-1

**Описание задания:**
1. `DockerConf/frontend.Dockerfile` (multi-stage):
   ```dockerfile
   FROM node:<точная версия>-alpine AS build
   WORKDIR /app
   COPY src/WebUI/package*.json ./
   RUN npm ci
   COPY src/WebUI/ ./
   RUN npm run build

   FROM nginx:<точная версия>-alpine
   COPY DockerConf/nginx.conf /etc/nginx/conf.d/default.conf
   COPY --from=build /app/dist /usr/share/nginx/html
   ```
   В compose у `frontend` — `image` из ghcr вместо монтирования папки `./frontend`.
2. `DockerConf/nginx.conf` переписать под SPA и прокси:
   ```nginx
   location /api/   { proxy_pass http://api:8080; proxy_set_header Host $host; proxy_set_header X-Forwarded-Proto $scheme; }
   location /hubs/  { proxy_pass http://api:8080;
                      proxy_http_version 1.1;
                      proxy_set_header Upgrade $http_upgrade;
                      proxy_set_header Connection "upgrade";
                      proxy_read_timeout 3600s; }
   location /health { proxy_pass http://api:8080; }
   location /       { try_files $uri $uri/ /index.html; }   # SPA: роутинг делает React
   ```
   Старые правила `/лента`, `/метчи`, `/Профиль` удалить (там к тому же опечатка: ссылка `/мэтчи` через «э», а маршрут `метчи` через «е»).
3. cloudflared: основной домен → `http://frontend:80`. Тогда фронт и API на одном origin, CORS в проде не нужен, а фронт ходит в API по относительному пути `/api/...`.
4. Лимит размера тела запроса: `client_max_body_size 6m;` — иначе nginx отрежет загрузку фото 5 МБ.
5. После переезда фронта в `src/WebUI` папку `frontend/` удалить (по решению DEC-7).

**Критерий готовности:**
- [ ] на стенде открывается фронт, регистрация и вход работают через `/api`;
- [ ] чат подключается по WebSocket: в DevTools → Network → WS статус `101`;
- [ ] прямой переход по адресу любой страницы SPA (например, `/chats/…`) и F5 не дают 404;
- [ ] загрузка фото 5 МБ проходит, 7 МБ — отклоняется с понятной ошибкой.

---

### DEV-6. Секреты и переменные окружения

**Исполнитель:** devops
**Зависит от:** —

**Описание задания:**
1. В compose у api добавить `AutoMapper__LicenseKey: ${AUTOMAPPER_LICENSE_KEY}` (ключ Community-лицензии; у Дани есть, передать лично, не через репозиторий).
2. `Jwt__Key: ${JWT_KEY:?JWT_KEY is required}` — синтаксис `:?` заставит compose упасть, если переменной нет. API тоже не стартует с ключом короче 32 символов — проверить, что ошибка видна в `docker compose logs api`.
3. Создать в корне `.env.example` (в `.gitignore` уже есть `.env`, а `.env.example` коммитим):
   ```
   POSTGRES_USER=
   POSTGRES_PASSWORD=
   POSTGRES_DB=astrology_matches
   MINIO_USER=
   MINIO_PASSWORD=
   MINIO_ENDPOINT=
   JWT_KEY=
   AUTOMAPPER_LICENSE_KEY=
   CLOUDFLARE_TUNNEL_TOKEN=
   API_IMAGE=
   ```
   с комментарием к каждой строке, что это и где взять.
4. На сервере в `.env` заменить пароли по умолчанию (`postgres`, `minioadmin`) на сгенерированные (`openssl rand -base64 24`). Убрать значения по умолчанию `:-postgres` / `:-minioadmin` из compose, чтобы забытый пароль не подставился молча.
5. Путь к `.env` в workflow (`C:/Users/PC/Desktop/AstrologyMetches/.env`) вынести в переменную репозитория (`vars.ENV_FILE_PATH`), чтобы не держать личный путь в коде.

**Критерий готовности:**
- [ ] `.env.example` закоммичен и перечисляет все переменные из compose;
- [ ] без `JWT_KEY` `docker compose up` падает с понятной ошибкой;
- [ ] на стенде нет паролей по умолчанию, в compose нет значений паролей по умолчанию;
- [ ] в репозитории нет секретов (`git grep -i "password\|secret\|key" -- docker-compose.yml .github` показывает только имена переменных).

---

### DEV-7. CI для фронта

**Исполнитель:** devops
**Зависит от:** WEB-1

**Описание задания:**
1. Новая job `frontend` в workflow:
   ```yaml
   frontend:
     runs-on: ubuntu-latest
     defaults: { run: { working-directory: src/WebUI } }
     steps:
       - uses: actions/checkout@v4
       - uses: actions/setup-node@v4
         with: { node-version: '<версия>', cache: npm, cache-dependency-path: src/WebUI/package-lock.json }
       - run: npm ci
       - run: npm run lint
       - run: npm test -- --run
       - run: npm run build
   ```
2. `docker-push` зависит от `frontend` и публикует образ `ghcr.io/<repo>/frontend` (Dockerfile из DEV-5).
3. `deploy` — `docker compose pull api frontend astro && docker compose up -d`.

**Критерий готовности:**
- [ ] PR с ошибкой линтера, упавшим тестом или ошибкой TypeScript не проходит CI;
- [ ] после мержа в `main` на стенде новая версия фронта (видно по изменению на странице).

---

### DEV-8. Обновить инструкции запуска

**Исполнитель:** devops + Даня
**Зависит от:** DEV-1…DEV-6

**Описание задания:**
1. `backend/dotnet/README.md`: локальный запуск через compose вместо ручных `docker run`:
   ```
   cp .env.example .env        # заполнить значения
   docker compose up -d postgres minio
   dotnet run --project backend/dotnet/Host/AstrologyMatches.Api --launch-profile http
   ```
   и как запустить всё целиком (`docker compose up -d --build`).
2. `AGENTS.md`, раздел «Команды»: убрать строку «Целевые команды, которых ещё нет: `docker compose up -d db minio` (ждём compose от devops)» и вписать реальные команды (имя сервиса — `postgres`, а не `db`).
3. Проверить инструкцию «с нуля» на машине, где проект ещё не запускали (или в чистой папке).

**Критерий готовности:**
- [ ] участник, который не запускал проект, поднимает его по README без вопросов (проверить на ком-то из команды);
- [ ] в `AGENTS.md` нет пометок о том, что compose ещё ждём.
