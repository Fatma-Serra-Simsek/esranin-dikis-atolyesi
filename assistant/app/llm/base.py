"""Model istemcisi arayüzü. Sağlayıcı değişirse yalnızca bu arayüzün uygulaması değişir."""

from collections.abc import AsyncIterator
from dataclasses import dataclass
from typing import Literal, Protocol


@dataclass(frozen=True)
class LlmMessage:
    role: Literal["user", "assistant"]
    content: str


class LlmError(Exception):
    """Model çağrısı başarısız oldu (ağ, zaman aşımı, sağlayıcı hatası)."""


class LlmClient(Protocol):
    def stream(self, system: str, messages: list[LlmMessage]) -> AsyncIterator[str]:
        """Sistem istemi ve mesajlarla modeli çağırır; yanıtı parça parça döner."""
        ...
