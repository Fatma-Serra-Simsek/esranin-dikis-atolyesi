import json
from pathlib import Path

import httpx
import pytest

from app.llm.base import LlmError, LlmMessage
from app.llm.gemini import GeminiClient, parse_sse_line

SAMPLE = (Path(__file__).parent / "data" / "gemini_stream_sample.txt").read_text(encoding="utf-8")


def make_client(handler) -> GeminiClient:
    return GeminiClient(
        api_key="test-anahtari", model="gemini-2.5-flash", transport=httpx.MockTransport(handler)
    )


async def collect(client: GeminiClient) -> list[str]:
    messages = [LlmMessage("user", "Keten nasıl yıkanır?")]
    return [chunk async for chunk in client.stream("sistem", messages)]


async def test_stream_decodes_sample_response():
    seen: dict = {}

    def handler(request: httpx.Request) -> httpx.Response:
        seen["url"] = str(request.url)
        seen["key"] = request.headers.get("x-goog-api-key")
        seen["body"] = json.loads(request.content)
        return httpx.Response(200, text=SAMPLE, headers={"content-type": "text/event-stream"})

    chunks = await collect(make_client(handler))

    assert chunks == [
        "Keten elbisenizi 30 derecede, ",
        "ters çevirerek yıkayın. Sıkmadan asarak kurutun.",
    ]
    assert "models/gemini-2.5-flash:streamGenerateContent" in seen["url"]
    assert "alt=sse" in seen["url"]
    assert seen["key"] == "test-anahtari"
    assert seen["body"]["systemInstruction"]["parts"][0]["text"] == "sistem"
    assert seen["body"]["contents"] == [
        {"role": "user", "parts": [{"text": "Keten nasıl yıkanır?"}]}
    ]


async def test_http_error_status_raises_llm_error():
    client = make_client(lambda request: httpx.Response(429, json={"error": {"code": 429}}))
    with pytest.raises(LlmError):
        await collect(client)


async def test_connection_error_raises_llm_error():
    def handler(request: httpx.Request) -> httpx.Response:
        raise httpx.ConnectError("bağlanamadı")

    with pytest.raises(LlmError):
        await collect(make_client(handler))


def test_error_payload_in_stream_raises():
    with pytest.raises(LlmError):
        parse_sse_line('data: {"error": {"code": 500, "status": "INTERNAL"}}')


def test_assistant_role_is_sent_as_model():
    client = GeminiClient(api_key="k", model="gemini-2.5-flash")
    body = client._body("s", [LlmMessage("user", "a"), LlmMessage("assistant", "b")])
    assert [c["role"] for c in body["contents"]] == ["user", "model"]
