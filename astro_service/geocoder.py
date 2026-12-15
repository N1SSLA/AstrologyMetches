import logging

from fastapi import HTTPException
from geopy.exc import GeocoderServiceError
from geopy.geocoders import Nominatim
from timezonefinder import TimezoneFinder
from sqlalchemy.orm import Session
from database import CityCache

logger = logging.getLogger(__name__)

# Инициализируем геокодер (OpenStreetMap) и офлайн-поиск таймзон
geolocator = Nominatim(user_agent="astro_dating_student_app")
tf = TimezoneFinder()


def get_city_info(db: Session, city_name: str) -> tuple[float, float, str]:
    normalized_name = city_name.strip().lower()
    if not normalized_name:
        raise HTTPException(status_code=400, detail="Укажите название города.")

    # 1. Сначала проверяем в нашей БД (кэш) — работает мгновенно и без интернета
    cached = db.query(CityCache).filter(CityCache.city_query == normalized_name).first()
    if cached:
        return float(cached.lat), float(cached.lng), cached.tz_str

    # 2. Если города нет в базе — ищем координаты через OpenStreetMap
    try:
        location = geolocator.geocode(city_name, timeout=5)
    except GeocoderServiceError:
        logger.exception("Не удалось получить координаты города %s", city_name)
        raise HTTPException(
            status_code=503,
            detail="Сервис геокодинга временно недоступен. Попробуйте позже."
        )

    if not location:
        raise HTTPException(
            status_code=400,
            detail=f"Город '{city_name}' не найден. Попробуйте уточнить название."
        )

    lat, lng = location.latitude, location.longitude

    # 3. По координатам офлайн определяем часовой пояс (например, Europe/Moscow)
    tz_str = tf.timezone_at(lng=lng, lat=lat)
    if not tz_str:
        tz_str = "UTC"

    # 4. Сохраняем город в БД, чтобы в следующий раз не ходить в интернет
    new_city = CityCache(
        city_query=normalized_name,
        lat=str(lat),
        lng=str(lng),
        tz_str=tz_str,
    )
    db.add(new_city)
    db.commit()

    return lat, lng, tz_str
