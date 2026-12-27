"""Yapılandırmaya göre model istemcisini seçer (ASSISTANT_PROVIDER = gemini | fake)."""

import logging

from app.config import Settings
from app.llm.base import LlmClient
from app.llm.fake import FakeClient
from app.llm.gemini import GeminiClient

logger = logging.getLogger(__name__)


def create_client(settings: Settings) -> LlmClient | None:
    """Sağlayıcıyı döner. gemini seçili ama anahtar yoksa None döner; fake'e düşülmez."""
    if settings.assistant_provider == "fake":
        return FakeClient()
    if not settings.gemini_api_key:
        logger.warning(
            "ASSISTANT_PROVIDER=gemini ama GEMINI_API_KEY tanımlı değil; /chat 503 dönecek."
        )
        return None
    return GeminiClient(settings.gemini_api_key, settings.gemini_model)
