import os
from pathlib import Path

from sqlalchemy import create_engine, Column, Integer, String, Text, UniqueConstraint, or_, and_
from sqlalchemy.orm import declarative_base, sessionmaker, Session

# По умолчанию БД лежит рядом с сервисом, а в Docker путь задаётся через ASTRO_DB_PATH
DEFAULT_DB_PATH = Path(__file__).resolve().parent / "astro_content.db"
DATABASE_PATH = Path(os.getenv("ASTRO_DB_PATH", DEFAULT_DB_PATH)).expanduser().resolve()
DATABASE_PATH.parent.mkdir(parents=True, exist_ok=True)

DATABASE_URL = f"sqlite:///{DATABASE_PATH.as_posix()}"

engine = create_engine(DATABASE_URL, connect_args={"check_same_thread": False})
SessionLocal = sessionmaker(autocommit=False, autoflush=False, bind=engine)
Base = declarative_base()


# Таблица точных интерпретаций для конкретных пар планет
class AspectInterpretation(Base):
    __tablename__ = "aspect_interpretations"

    id = Column(Integer, primary_key=True, index=True)
    planet_1 = Column(String(20), nullable=False)
    planet_2 = Column(String(20), nullable=False)
    aspect = Column(String(20), nullable=False)
    title = Column(String(100), nullable=False)
    description = Column(Text, nullable=False)

    __table_args__ = (
        UniqueConstraint("planet_1", "planet_2", "aspect", name="uix_planets_aspect"),
    )


# Таблица запасных шаблонов по типу аспекта (если точной пары нет)
class AspectTemplate(Base):
    __tablename__ = "aspect_templates"

    aspect = Column(String(20), primary_key=True)
    template_text = Column(Text, nullable=False)


# Добавьте этот класс в database.py (после AspectTemplate)
class CityCache(Base):
    __tablename__ = "city_cache"

    city_query = Column(String(100), primary_key=True)  # например: "пермь"
    lat = Column(String(30), nullable=False)
    lng = Column(String(30), nullable=False)
    tz_str = Column(String(50), nullable=False)



PLANET_RU = {
    "Sun": "Солнце",
    "Moon": "Луна",
    "Mercury": "Меркурий",
    "Venus": "Венера",
    "Mars": "Марс",
}

ASPECT_RU = {
    "conjunction": "Соединение",
    "trine": "Трин",
    "sextile": "Секстиль",
    "square": "Квадрат",
    "opposition": "Оппозиция",
}


def get_interpretation_from_db(db: Session, p1: str, aspect: str, p2: str) -> dict:
    # 1. Ищем точную комбинацию в БД (в любом порядке планет)
    exact = db.query(AspectInterpretation).filter(
        AspectInterpretation.aspect == aspect,
        or_(
            and_(AspectInterpretation.planet_1 == p1, AspectInterpretation.planet_2 == p2),
            and_(AspectInterpretation.planet_1 == p2, AspectInterpretation.planet_2 == p1),
        )
    ).first()

    if exact:
        return {"title": exact.title, "description": exact.description}

    # 2. Если точной комбинации нет — подставляем в шаблон из БД
    p1_name = PLANET_RU.get(p1, p1)
    p2_name = PLANET_RU.get(p2, p2)
    asp_name = ASPECT_RU.get(aspect, aspect)

    title = f"{p1_name} — {asp_name} — {p2_name}"
    tmpl = db.query(AspectTemplate).filter(AspectTemplate.aspect == aspect).first()

    if tmpl:
        desc = tmpl.template_text.format(p1=p1_name, p2=p2_name)
    else:
        desc = f"Взаимодействие ({p1_name} и {p2_name}) создаёт особую динамику в ваших отношениях."

    return {"title": title, "description": desc}
