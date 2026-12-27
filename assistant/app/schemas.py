"""/chat isteğinin şeması.

.NET API kendi doğrulamasını önce yapar; buradaki sınırlar ikinci kattır.
"""

from typing import Literal

from pydantic import BaseModel, Field


class ChatMessage(BaseModel):
    role: Literal["user", "assistant"]
    content: str = Field(max_length=4000)


class Faq(BaseModel):
    question: str = Field(min_length=1, max_length=300)
    answer: str = Field(min_length=1, max_length=2000)
    category: str | None = None


class ChatRequest(BaseModel):
    message: str = Field(min_length=1, max_length=1000)
    history: list[ChatMessage] = Field(default_factory=list, max_length=20)
    faqs: list[Faq] = Field(default_factory=list, max_length=200)


class HealthResponse(BaseModel):
    status: Literal["ok"] = "ok"
