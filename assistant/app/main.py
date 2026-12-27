"""Esra'nın Dikiş Atölyesi demo asistan servisi.

Tarayıcı bu servise doğrudan bağlanmaz; yalnızca .NET API çağırır. Servis durumsuzdur:
SSS kayıtları ve konuşma geçmişi her istekte gelir, veritabanına bağlanılmaz.
"""

from collections.abc import AsyncIterator

from fastapi import FastAPI
from fastapi.responses import StreamingResponse

from app import sse
from app.llm.base import LlmMessage
from app.llm.fake import FakeClient
from app.schemas import ChatRequest, HealthResponse

app = FastAPI(title="Esra'nın Dikiş Atölyesi asistan servisi", version="0.1.0")

_client = FakeClient()


@app.get("/health", response_model=HealthResponse)
async def health() -> HealthResponse:
    return HealthResponse()


@app.post("/chat")
async def chat(request: ChatRequest) -> StreamingResponse:
    messages = [LlmMessage(m.role, m.content) for m in request.history]
    messages.append(LlmMessage("user", request.message))

    async def events() -> AsyncIterator[str]:
        async for chunk in _client.stream("", messages):
            yield sse.data(chunk)
        yield sse.done()

    return StreamingResponse(
        events(),
        media_type="text/event-stream",
        headers={"Cache-Control": "no-cache", "X-Accel-Buffering": "no"},
    )
