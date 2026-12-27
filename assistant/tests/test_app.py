from fastapi.testclient import TestClient

from app.main import app
from tests.sse_helpers import parse_sse

client = TestClient(app)


def test_health_returns_ok():
    response = client.get("/health")
    assert response.status_code == 200
    assert response.json() == {"status": "ok"}


def test_chat_streams_chunks_and_ends_with_done():
    response = client.post("/chat", json={"message": "Merhaba", "history": [], "faqs": []})
    assert response.status_code == 200
    assert response.headers["content-type"].startswith("text/event-stream")
    events = parse_sse(response.text)
    texts = [data for name, data in events if name == "message"]
    assert len(texts) >= 2
    assert events[-1] == ("done", "")


def test_chat_rejects_empty_message_with_422():
    response = client.post("/chat", json={"message": "", "history": [], "faqs": []})
    assert response.status_code == 422


def test_chat_rejects_too_long_message_with_422():
    response = client.post("/chat", json={"message": "a" * 1001})
    assert response.status_code == 422


def test_chat_rejects_more_than_20_history_messages_with_422():
    history = [{"role": "user", "content": "soru"}] * 21
    response = client.post("/chat", json={"message": "Merhaba", "history": history})
    assert response.status_code == 422


def test_chat_rejects_more_than_200_faqs_with_422():
    faqs = [{"question": "Soru?", "answer": "Yanıt.", "category": None}] * 201
    response = client.post("/chat", json={"message": "Merhaba", "faqs": faqs})
    assert response.status_code == 422
