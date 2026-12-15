from contextlib import asynccontextmanager
from typing import Optional
from fastapi import FastAPI, Depends
from pydantic import BaseModel, Field
from sqlalchemy.orm import Session
from kerykeion import AstrologicalSubjectFactory, SynastryAspects

from fastapi.responses import Response
from kerykeion import ChartDataFactory, ChartDrawer

from database import SessionLocal, get_interpretation_from_db
from geocoder import get_city_info
from seed import seed_data


# Автоматически создаём таблицы и заполняем БД при старте сервиса
@asynccontextmanager
async def lifespan(app: FastAPI):
    seed_data()
    yield


app = FastAPI(
    title="Astrology Dating Microservice",
    description="Микросервис расчёта натальной карты и совместимости для приложения знакомств",
    version="1.0.0",
    lifespan=lifespan,
)


def get_db():
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()


# --- Pydantic-схемы ---
class BirthData(BaseModel):
    name: str = Field(..., example="Юлия")
    year: int = Field(..., example=2005)
    month: int = Field(..., example=7)
    day: int = Field(..., example=19)
    hour: Optional[int] = Field(None, ge=0, le=23, example=18)
    minute: Optional[int] = Field(None, ge=0, le=59, example=30)
    city: str = Field(..., example="Куеда")


class CompatibilityRequest(BaseModel):
    user_a: BirthData
    user_b: BirthData


# --- Вспомогательная функция расчёта субъекта ---
def build_subject(data: BirthData, db: Session):
    lat, lng, tz_str = get_city_info(db, data.city)

    has_time = data.hour is not None and data.minute is not None
    hour = data.hour if has_time else 12
    minute = data.minute if has_time else 0

    subject = AstrologicalSubjectFactory.from_birth_data(
        name=data.name,
        year=data.year,
        month=data.month,
        day=data.day,
        hour=hour,
        minute=minute,
        city=data.city,
        lat=lat,
        lng=lng,
        tz_str=tz_str,
        online=False,
    )
    return subject, has_time


# --- Веса пар ядра отношений и мажорные аспекты ---
PAIR_WEIGHTS = {
    frozenset({"Sun", "Moon"}): 12.0,      # Взаимопонимание и поддержка
    frozenset({"Venus", "Mars"}): 12.0,    # Романтика, страсть и химия
    frozenset({"Moon"}): 10.0,             # Быт и эмоциональный комфорт
    frozenset({"Mercury"}): 7.0,           # Общение на одной волне
    frozenset({"Mercury", "Sun"}): 7.0,    # Понимание идей и взглядов
    frozenset({"Mercury", "Moon"}): 7.0,   # Умение обсуждать чувства
}

MAJOR_ASPECTS = {"conjunction", "trine", "sextile", "square", "opposition"}


def get_match_label(percent: int) -> str:
    if percent >= 80:
        return "Идеальный метч"
    elif percent >= 65:
        return "Высокая совместимость"
    elif percent >= 45:
        return "Хороший потенциал"
    return "Непростой союз (много контрастов)"


# --- Проверка работы сервиса ---
@app.get("/", summary="Проверка работоспособности сервиса")
def health_check():
    return {
        "status": "ok",
        "service": "Astrology Dating Microservice",
        "docs_url": "/docs",
    }


@app.get("/health", summary="Проверка работоспособности для Docker")
def health():
    return {"status": "ok"}

"""
# --- Эндпоинт 1: Главные аспекты о человеке ---
@app.post("/profile", summary="Получить астрологический профиль пользователя")
def get_natal_profile(data: BirthData, db: Session = Depends(get_db)):
    subject, has_time = build_subject(data, db)

    return {
        "name": subject.name,
        "city": data.city,
        "has_birth_time": has_time,
        "core_planets": {
            "sun": {"sign": subject.sun.sign, "element": subject.sun.element},
            "moon": {"sign": subject.moon.sign, "element": subject.moon.element},
            "ascendant": (
                {"sign": subject.ascendant.sign, "element": subject.ascendant.element}
                if has_time
                else None
            ),
            "venus": {"sign": subject.venus.sign, "element": subject.venus.element},
            "mars": {"sign": subject.mars.sign, "element": subject.mars.element},
        },
    }
"""
# со стихиями
@app.post("/profile", summary="Получить астрологический профиль пользователя")
def get_natal_profile(data: BirthData, db: Session = Depends(get_db)):
    subject, has_time = build_subject(data, db)

    planets = [subject.sun, subject.moon, subject.venus, subject.mars]
    if has_time:
        planets.append(subject.ascendant)

    counts = {"Fire": 0, "Earth": 0, "Air": 0, "Water": 0}
    for p in planets:
        if p.element in counts:
            counts[p.element] += 1

    total = len(planets)
    elements_percent = {
        "fire": round((counts["Fire"] / total) * 100),
        "earth": round((counts["Earth"] / total) * 100),
        "air": round((counts["Air"] / total) * 100),
        "water": round((counts["Water"] / total) * 100),
    }

    return {
        "name": subject.name,
        "city": data.city,
        "has_birth_time": has_time,
        "elements_percent": elements_percent,
        "core_planets": {
            "sun": {"sign": subject.sun.sign, "element": subject.sun.element},
            "moon": {"sign": subject.moon.sign, "element": subject.moon.element},
            "ascendant": (
                {"sign": subject.ascendant.sign, "element": subject.ascendant.element}
                if has_time
                else None
            ),
            "venus": {"sign": subject.venus.sign, "element": subject.venus.element},
            "mars": {"sign": subject.mars.sign, "element": subject.mars.element},
        },
    }


# --- Эндпоинт 2: Совместимость пары ---
@app.post("/compatibility", summary="Рассчитать совместимость двух пользователей")
def get_compatibility(req: CompatibilityRequest, db: Session = Depends(get_db)):
    subj_a, _ = build_subject(req.user_a, db)
    subj_b, _ = build_subject(req.user_b, db)

    synastry = SynastryAspects(subj_a, subj_b)

    key_aspects = []
    score_delta = 0.0

    for asp in synastry.all_aspects:
        pair = frozenset({asp.p1_name, asp.p2_name})
        if pair in PAIR_WEIGHTS and asp.aspect in MAJOR_ASPECTS:
            info = get_interpretation_from_db(db, asp.p1_name, asp.aspect, asp.p2_name)
            is_passion_spark = (pair == frozenset({"Venus", "Mars"})) and (
                asp.aspect in {"square", "opposition"}
            )

            # Взвешенный расчёт вклада аспекта в процент совместимости
            weight = PAIR_WEIGHTS[pair]
            orb_factor = max(0.3, 1.0 - (asp.orbit / 10.0))

            if asp.aspect in {"conjunction", "trine"}:
                aspect_multiplier = 1.0
            elif asp.aspect == "sextile":
                aspect_multiplier = 0.7
            elif is_passion_spark:
                aspect_multiplier = 0.4
            else:
                aspect_multiplier = -0.5

            score_delta += weight * aspect_multiplier * orb_factor

            key_aspects.append({
                "title": info["title"],
                "description": info["description"],
                "is_harmonious": asp.aspect in {"conjunction", "trine", "sextile"},
                "is_passion_spark": is_passion_spark,
                "orb": round(asp.orbit, 2),
            })

    match_percent = max(15, min(99, round(50 + score_delta)))
    key_aspects.sort(key=lambda x: x["orb"])

    return {
        "user_a": subj_a.name,
        "user_b": subj_b.name,
        "match_percent": match_percent,
        "score_description": get_match_label(match_percent),
        "core_aspects": key_aspects,
    }

@app.post("/chart", summary="Сгенерировать SVG-картинку натальной карты")
def get_natal_chart_svg(data: BirthData, db: Session = Depends(get_db)):
    subject, _ = build_subject(data, db)

    # 1. Формируем данные для отрисовки натальной карты
    chart_data = ChartDataFactory.create_natal_chart_data(subject)

    # 2. Генерируем SVG-строку (без сохранения мусорных файлов на диск)
    drawer = ChartDrawer(chart_data=chart_data, theme="classic")
    svg_string = drawer.generate_svg_string()

    # 3. Возвращаем как полноценную векторную картинку (image/svg+xml)
    return Response(content=svg_string, media_type="image/svg+xml")

@app.get("/city-info", summary="Узнать координаты и часовой пояс по названию города")
def check_city_timezone(city: str, db: Session = Depends(get_db)):
    lat, lng, tz_str = get_city_info(db, city)
    return {
        "city": city,
        "lat": lat,
        "lng": lng,
        "timezone": tz_str,
    }


"""

@app.post("/chart", summary="Сгенерировать минималистичную SVG-карту для профиля")
def get_natal_chart_svg(data: BirthData, db: Session = Depends(get_db)):
    subject, has_time = build_subject(data, db)

    # Оставляем только личные планеты (и Асцендент, если известно время рождения)
    points = ["Sun", "Moon", "Mercury", "Venus", "Mars"]
    if has_time:
        points.append("Ascendant")

    # 1. Формируем упрощённые данные карты (без паутины аспектов и лишних точек)
    chart_data = ChartDataFactory.create_natal_chart_data(
        subject,
        active_points=points,
        active_aspects=[],  # Убираем линии аспектов внутри круга для чистоты
    )

    # 2. Рисуем минималистичный SVG
    drawer = ChartDrawer(
        chart_data=chart_data,
        theme="light",
        chart_language="RU",
        custom_title=f"Карта: {subject.name}",
    )
    svg_string = drawer.generate_svg_string(minify=True)

    return Response(content=svg_string, media_type="image/svg+xml")
"""

