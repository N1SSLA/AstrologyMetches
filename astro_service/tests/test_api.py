import pytest
from fastapi import HTTPException
from geopy.exc import GeocoderUnavailable

from database import SessionLocal
from geocoder import get_city_info


def birth_data(**overrides):
    data = {
        "name": "Тест",
        "year": 2000,
        "month": 1,
        "day": 1,
        "hour": 12,
        "minute": 0,
        "city": "Москва",
    }
    data.update(overrides)
    return data


def test_health(client):
    response = client.get("/health")

    assert response.status_code == 200
    assert response.json() == {"status": "ok"}


def test_profile_returns_planets_and_elements(client):
    response = client.post("/profile", json=birth_data())

    assert response.status_code == 200
    body = response.json()
    assert body["has_birth_time"] is True
    assert body["core_planets"]["sun"]["sign"]
    assert body["core_planets"]["ascendant"]["sign"]
    assert sum(body["elements_percent"].values()) == 100


def test_profile_without_time_has_no_ascendant(client):
    response = client.post("/profile", json=birth_data(hour=None, minute=None))

    assert response.status_code == 200
    body = response.json()
    assert body["has_birth_time"] is False
    assert body["core_planets"]["ascendant"] is None


def test_compatibility_returns_percent_and_aspects(client):
    response = client.post(
        "/compatibility",
        json={"user_a": birth_data(name="А"), "user_b": birth_data(name="Б")},
    )

    assert response.status_code == 200
    body = response.json()
    assert 15 <= body["match_percent"] <= 99
    assert isinstance(body["core_aspects"], list)


def test_chart_returns_svg(client):
    response = client.post("/chart", json=birth_data())

    assert response.status_code == 200
    assert response.headers["content-type"].startswith("image/svg+xml")
    assert "<svg" in response.text


def test_city_info_uses_geocoder(client):
    response = client.get("/city-info", params={"city": "Москва"})

    assert response.status_code == 200
    assert response.json()["timezone"] == "Europe/Moscow"


def test_seeded_city_is_available_without_geocoder(client):
    db = SessionLocal()
    try:
        lat, lng, timezone = get_city_info(db, "Куеда")
    finally:
        db.close()

    assert lat == pytest.approx(56.4267)
    assert lng == pytest.approx(55.5942)
    assert timezone == "Asia/Yekaterinburg"


def test_geocoder_unavailable_returns_503(client, monkeypatch):
    def fail(*args, **kwargs):
        raise GeocoderUnavailable("Nominatim недоступен")

    monkeypatch.setattr("geocoder.geolocator.geocode", fail)

    db = SessionLocal()
    try:
        with pytest.raises(HTTPException) as error:
            get_city_info(db, "Неизвестный город")
    finally:
        db.close()

    assert error.value.status_code == 503
