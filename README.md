# AstrologyMatches

Веб-приложение для знакомств с расчётом астрологической совместимости: пользователь заполняет анкету и данные рождения, получает натальную карту, смотрит кандидатов с процентом совместимости, свайпает и видит мэтчи.

## Стек

- **WebUI**: статический HTML/CSS/JS в `frontend/` (React-версия в `src/WebUI` пока не подключена)
- **App**: ASP.NET Core Web API (.NET 10, EF Core + PostgreSQL, MinIO) в `backend/dotnet`
- **AstroService**: Python-микросервис астрологических расчётов в `astro_service/`

## Быстрый запуск через Docker Compose

Из корня репозитория:

```bash
cp .env.example .env
# задайте JWT_KEY (не короче 32 символов) и при необходимости пароли БД/MinIO
docker compose up --build
```

После запуска:

- фронтенд: http://localhost:8080
- Swagger: http://localhost:8080/swagger (при `ASPNETCORE_ENVIRONMENT=Development`)
- health API: http://localhost:8080/health
- MinIO console: http://localhost:9001

Compose поднимает PostgreSQL, MinIO, AstroService, применяет миграции всех модулей сервисом `migrate` и запускает API. Остановить: `docker compose down`. Удалить данные: `docker compose down -v`.

## Основные сценарии API

- `POST /api/users/register`, `POST /api/users/login` — регистрация и вход
- `GET/PUT /api/profiles/me` — анкета (в том числе био, пол, интересы и цель знакомства) и данные рождения
- `POST /api/profiles/me/photos` — загрузка фото
- `GET /api/astrology/me/natal-profile`, `GET /api/astrology/me/chart` — натальная карта
- `GET /api/astrology/city-info?city=Пермь` — координаты и часовой пояс города
- `GET /api/astrology/compatibility/{userId}` — совместимость с пользователем
- `GET /api/matching/candidates` — лента кандидатов с совместимостью и всеми фото
- `POST /api/matching/swipes` — свайп (`like` / `pass`)
- `GET /api/matching/matches` — мэтчи
- `GET /api/chat/chats` — чаты по активным мэтчам
- `GET /api/notifications` — уведомления пользователя

## Тесты и сборка

```bash
dotnet tool restore
dotnet build backend/dotnet
dotnet test backend/dotnet

cd astro_service
pip install -r requirements-dev.txt
pytest -q
```

Подробности запуска без Docker, миграций и секретов — в [`backend/dotnet/README.md`](backend/dotnet/README.md). Правила проекта — в [`AGENTS.md`](AGENTS.md).
