"""Gemini API istemcisi (ücretsiz katman; onay bekleyen G8 kararı).

Akışlı üretim ucu httpx ile çağrılır; ek SDK kullanılmaz. Anahtar yalnızca assistant/.env'den gelir.
"""

import json
from collections.abc import AsyncIterator

import httpx

from app.llm.base import LlmError, LlmMessage

BASE_URL = "https://generativelanguage.googleapis.com/v1beta"
REQUEST_TIMEOUT_SECONDS = 20.0


class GeminiClient:
    def __init__(
        self,
        api_key: str,
        model: str,
        transport: httpx.AsyncBaseTransport | None = None,
        base_url: str = BASE_URL,
    ) -> None:
        self._api_key = api_key
        self._model = model
        self._transport = transport
        self._base_url = base_url.rstrip("/")

    def _body(self, system: str, messages: list[LlmMessage]) -> dict:
        generation_config: dict = {"temperature": 0.2, "maxOutputTokens": 400}
        if "flash" in self._model:
            # Flash modellerinde düşünme adımı kapatılır; ilk parça süresi (NFR-04) için.
            generation_config["thinkingConfig"] = {"thinkingBudget": 0}
        return {
            "systemInstruction": {"parts": [{"text": system}]},
            "contents": [
                {
                    "role": "model" if m.role == "assistant" else "user",
                    "parts": [{"text": m.content}],
                }
                for m in messages
            ],
            "generationConfig": generation_config,
        }

    async def stream(self, system: str, messages: list[LlmMessage]) -> AsyncIterator[str]:
        url = f"{self._base_url}/models/{self._model}:streamGenerateContent"
        try:
            async with (
                httpx.AsyncClient(
                    transport=self._transport, timeout=REQUEST_TIMEOUT_SECONDS
                ) as client,
                client.stream(
                    "POST",
                    url,
                    params={"alt": "sse"},
                    headers={"x-goog-api-key": self._api_key},
                    json=self._body(system, messages),
                ) as response,
            ):
                if response.status_code != 200:
                    raise LlmError(f"Gemini HTTP {response.status_code}")
                async for line in response.aiter_lines():
                    text = parse_sse_line(line)
                    if text:
                        yield text
        except httpx.HTTPError as exc:
            raise LlmError(f"Gemini bağlantı hatası: {type(exc).__name__}") from exc


def parse_sse_line(line: str) -> str:
    """Gemini'nin SSE satırındaki (data: {json}) metin parçalarını birleştirir."""
    if not line.startswith("data:"):
        return ""
    payload = line[len("data:") :].strip()
    if not payload:
        return ""
    try:
        data = json.loads(payload)
    except json.JSONDecodeError as exc:
        raise LlmError("Gemini yanıtı çözülemedi") from exc
    if "error" in data:
        raise LlmError(f"Gemini hatası: {data['error'].get('status', 'bilinmiyor')}")
    parts = []
    for candidate in data.get("candidates", []):
        for part in candidate.get("content", {}).get("parts", []):
            if not part.get("thought"):
                parts.append(part.get("text", ""))
    return "".join(parts)
