"""Servis ayarları (pydantic-settings).

Değerler ortam değişkenlerinden ve assistant/.env dosyasından okunur.
"""

from functools import lru_cache
from typing import Literal

from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_file=".env", env_file_encoding="utf-8", extra="ignore")

    assistant_provider: Literal["gemini", "fake"] = "fake"
    gemini_api_key: str | None = None
    gemini_model: str = "gemini-2.5-flash"
    log_level: str = "INFO"


@lru_cache
def get_settings() -> Settings:
    return Settings()
