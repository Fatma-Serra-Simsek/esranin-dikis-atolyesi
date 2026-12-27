"""Esra'nın Dikiş Atölyesi demo asistan servisi.

Tarayıcı bu servise doğrudan bağlanmaz; yalnızca .NET API çağırır. Servis durumsuzdur:
SSS kayıtları ve konuşma geçmişi her istekte gelir, veritabanına bağlanılmaz.
"""

import logging
import time
import uuid
from collections.abc import AsyncIterator
from contextlib import asynccontextmanager

from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse, StreamingResponse

from app import sse
from app.config import get_settings
from app.llm.base import LlmClient, LlmError
from app.llm.factory import create_client
from app.logging import configure_logging
from app.prompt import build_messages, build_system_prompt
from app.schemas import ChatRequest, HealthResponse

logger = logging.getLogger("app.chat")


@asynccontextmanager
async def lifespan(app: FastAPI):
    settings = get_settings()
    configure_logging(settings.log_level)
    app.state.llm = create_client(settings)
    logger.info("Asistan servisi açıldı; sağlayıcı=%s", settings.assistant_provider)
    yield


app = FastAPI(title="Esra'nın Dikiş Atölyesi asistan servisi", version="0.1.0", lifespan=lifespan)


@app.get("/health", response_model=HealthResponse)
async def health() -> HealthResponse:
    return HealthResponse()


@app.post("/chat", response_model=None)
async def chat(body: ChatRequest, request: Request) -> StreamingResponse | JSONResponse:
    client: LlmClient | None = request.app.state.llm
    if client is None:
        return JSONResponse(
            status_code=503, content={"detail": "Model sağlayıcısı yapılandırılmamış."}
        )

    request_id = request.headers.get("x-request-id") or uuid.uuid4().hex
    system = build_system_prompt(body.faqs)
    messages = build_messages(body.history, body.message)

    async def events() -> AsyncIterator[str]:
        started = time.perf_counter()
        chunks = 0
        outcome = "ok"
        try:
            async for chunk in client.stream(system, messages):
                if chunk:
                    chunks += 1
                    yield sse.data(chunk)
        except LlmError as exc:
            outcome = "error"
            logger.error("Model hatası (istek=%s): %s", request_id, exc)
            yield sse.error()
        except Exception:
            outcome = "error"
            logger.exception("Beklenmeyen hata (istek=%s)", request_id)
            yield sse.error()
        finally:
            # Mesaj metni loglanmaz; yalnızca istek kimliği, süre ve parça sayısı.
            logger.info(
                "chat istek=%s sonuc=%s sure_ms=%d parca=%d sss=%d gecmis=%d",
                request_id,
                outcome,
                (time.perf_counter() - started) * 1000,
                chunks,
                len(body.faqs),
                len(body.history),
            )
        yield sse.done()

    return StreamingResponse(
        events(),
        media_type="text/event-stream",
        headers={"Cache-Control": "no-cache", "X-Accel-Buffering": "no"},
    )
