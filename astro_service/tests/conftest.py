import os
import tempfile
from pathlib import Path

import pytest

TEST_DB_PATH = Path(tempfile.gettempdir()) / f"astro_service_test_{os.getpid()}.db"
TEST_DB_PATH.unlink(missing_ok=True)
os.environ["ASTRO_DB_PATH"] = str(TEST_DB_PATH)


@pytest.fixture(scope="session")
def client():
    from fastapi.testclient import TestClient

    from main import app

    with TestClient(app) as test_client:
        yield test_client
    TEST_DB_PATH.unlink(missing_ok=True)


@pytest.fixture(autouse=True)
def mock_geocoder(monkeypatch):
    import main

    monkeypatch.setattr(
        main,
        "get_city_info",
        lambda db, city: (55.7558, 37.6173, "Europe/Moscow"),
    )
