"""Anahtarsız sahte sağlayıcı (geliştirme, testler ve CI)."""

import asyncio
from collections.abc import AsyncIterator

from app.llm.base import LlmMessage

FIXED_REPLY = (
    "Merhaba, ben atölyenin demo asistanıyım. "
    "Bu yanıt sahte sağlayıcıdan geliyor. "
    "Gerçek yanıtlar sık sorulan sorulara dayanacak."
)


def split_into_chunks(text: str, parts: int = 3) -> list[str]:
    """Metni kelime sınırlarından yaklaşık eşit parçalara böler (boşluklar korunur)."""
    words = text.split(" ")
    if len(words) <= parts:
        return [w + (" " if i < len(words) - 1 else "") for i, w in enumerate(words)]
    size = -(-len(words) // parts)
    chunks = []
    for i in range(0, len(words), size):
        piece = " ".join(words[i : i + size])
        if i + size < len(words):
            piece += " "
        chunks.append(piece)
    return chunks


class FakeClient:
    def __init__(self, delay_seconds: float = 0.05) -> None:
        self._delay = delay_seconds

    async def stream(self, system: str, messages: list[LlmMessage]) -> AsyncIterator[str]:
        for chunk in split_into_chunks(FIXED_REPLY):
            await asyncio.sleep(self._delay)
            yield chunk
