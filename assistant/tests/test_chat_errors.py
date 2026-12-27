from collections.abc import AsyncIterator

from fastapi.testclient import TestClient

from app.llm.base import LlmError, LlmMessage
from app.main import app
from tests.sse_helpers import parse_sse


class FailingClient:
    def __init__(self, chunks_before_error: int) -> None:
        self._before = chunks_before_error

    async def stream(self, system: str, messages: list[LlmMessage]) -> AsyncIterator[str]:
        for i in range(self._before):
            yield f"parça{i} "
        raise LlmError("model düştü")


def test_model_error_sends_error_event_then_done(client):
    app.state.llm = FailingClient(chunks_before_error=2)
    response = client.post("/chat", json={"message": "Merhaba"})
    events = parse_sse(response.text)
    assert [name for name, _ in events] == ["message", "message", "error", "done"]


def test_missing_gemini_key_returns_503(monkeypatch):
    monkeypatch.setenv("ASSISTANT_PROVIDER", "gemini")
    with TestClient(app) as test_client:
        response = test_client.post("/chat", json={"message": "Merhaba"})
    assert response.status_code == 503


def test_price_question_is_redirected_end_to_end(client):
    faqs = [{"question": "Keten nasıl yıkanır?", "answer": "30 derecede yıkayın."}]
    response = client.post("/chat", json={"message": "Bu elbise kaç TL?", "faqs": faqs})
    text = "".join(data for name, data in parse_sse(response.text) if name == "message")
    assert "Esra verir" in text
    assert "TL" not in text


def test_message_text_is_not_logged(client, caplog):
    caplog.set_level("INFO")
    secret = "gizli-mesaj-metni-123"
    client.post("/chat", json={"message": secret})
    assert any("chat istek=" in r.getMessage() for r in caplog.records)
    assert all(secret not in r.getMessage() for r in caplog.records)
