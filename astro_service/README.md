# AstroService

Микросервис астрологических расчётов для AstrologyMatches. Считает натальный профиль, совместимость пары и SVG натальной карты.

## Запуск локально

Нужен Python 3.12.

```bash
python -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
uvicorn main:app --host 0.0.0.0 --port 8000
```

Swagger: `http://localhost:8000/docs`.

## Запуск в Docker

```bash
docker build -t astro-service .
docker run --rm -p 8000:8000 -v astro-content-data:/data astro-service
```

В контейнере база лежит в `/data/astro_content.db`. Путь можно переопределить переменной `ASTRO_DB_PATH`.

## Эндпоинты

| Метод | Путь | Назначение |
|---|---|---|
| `GET` | `/` | Информация о сервисе |
| `GET` | `/health` | Проверка работоспособности для Docker |
| `POST` | `/profile` | Натальный профиль: планеты и стихии |
| `POST` | `/compatibility` | Совместимость двух людей |
| `POST` | `/chart` | SVG натальной карты |
| `GET` | `/city-info` | Координаты и часовой пояс города |

### Пример запроса

```bash
curl -X POST http://localhost:8000/profile \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Юлия",
    "year": 2005,
    "month": 7,
    "day": 19,
    "hour": 18,
    "minute": 30,
    "city": "Куеда"
  }'
```

Если время рождения неизвестно, `hour` и `minute` можно не передавать или передать `null`. Тогда Асцендент в ответе будет `null`.

`/profile` возвращает:

- `name`, `city`, `has_birth_time`;
- `elements_percent` с ключами `fire`, `earth`, `air`, `water`;
- `core_planets` с `sun`, `moon`, `ascendant`, `venus`, `mars`, у каждой планеты `sign` и `element`.

`/compatibility` принимает `user_a` и `user_b`, возвращает `match_percent`, `score_description` и список `core_aspects`.

`/chart` возвращает `image/svg+xml`.

## Города

Координаты и часовой пояс ищутся в таблице `city_cache`. Несколько городов уже заполнены при старте: Куеда, Менделеево, Пермь, Москва, Санкт-Петербург, Новосибирск.

Если города нет в кэше, сервис обращается к Nominatim (OpenStreetMap). Нужен доступ в интернет. Если Nominatim недоступен, вернётся `503`, если город не найден — `400`.

## Тесты

```bash
pip install -r requirements-dev.txt
pytest
```

Тесты не ходят в интернет: геокодер подменяется через `monkeypatch`, а БД создаётся во временном файле.

## Переменные окружения

| Переменная | По умолчанию | Назначение |
|---|---|---|
| `ASTRO_DB_PATH` | `astro_content.db` рядом с `database.py` | Путь к SQLite-базе |
