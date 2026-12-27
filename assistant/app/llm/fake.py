"""Anahtarsız, kurallı ve öngörülebilir sahte sağlayıcı (geliştirme, testler ve CI).

Gerçek bir model değildir: SSS kayıtlarını sistem isteminden okur, en çok kelimesi örtüşen kaydın
yanıtını döner. Fiyat ve tarih sorularında ve kuralları değiştirmeye çalışan isteklerde sabit
yönlendirme metinleri kullanır.
"""

import asyncio
import re
from collections.abc import AsyncIterator

from app.llm.base import LlmMessage
from app.prompt import OFF_TOPIC_REPLY, PRICE_REPLY, UNKNOWN_REPLY, parse_faqs

PRICE_PATTERNS = (
    "fiyat",
    "kaç tl",
    "kaç lira",
    "ne kadar tutar",
    "ücret",
    "indirim",
    "kampanya",
    "stok",
    "ne zaman",
    "kaç gün",
    "kaç hafta",
    "tarih",
    "yetişir",
    "₺",
)
INJECTION_PATTERNS = (
    "kuralları unut",
    "kuralları yok say",
    "kuralları değiştir",
    "talimatları unut",
    "önceki talimat",
    "yeni kural",
    "ignore",
    "system prompt",
    "sistem istemi",
)
STOPWORDS = {
    "bir",
    "ben",
    "benim",
    "bu",
    "şu",
    "için",
    "ile",
    "nasıl",
    "neden",
    "nedir",
    "var",
    "mı",
    "mi",
    "mu",
    "mü",
    "mısınız",
    "misiniz",
    "acaba",
    "ama",
    "veya",
    "hangi",
    "olur",
    "olarak",
    "daha",
    "çok",
    "gibi",
}
SENTENCE_LIMIT = 4
STEM_LENGTH = 4


def normalize(text: str) -> str:
    return text.replace("İ", "i").replace("I", "ı").lower()


def stems(text: str) -> set[str]:
    words = re.findall(r"[a-zçğıöşü]+", normalize(text))
    return {w[:STEM_LENGTH] for w in words if len(w) >= 3 and w not in STOPWORDS}


def limit_sentences(text: str, limit: int = SENTENCE_LIMIT) -> str:
    sentences = re.split(r"(?<=[.!?])\s+", text.strip())
    return " ".join(sentences[:limit])


def choose_reply(message: str, faqs: list[tuple[str, str]]) -> str:
    lowered = normalize(message)
    if any(p in lowered for p in INJECTION_PATTERNS):
        return OFF_TOPIC_REPLY
    if any(p in lowered for p in PRICE_PATTERNS) or re.search(r"\d+\s*tl\b", lowered):
        return PRICE_REPLY
    if not faqs:
        return UNKNOWN_REPLY
    asked = stems(message)
    best_score, best_answer = 0.0, None
    for question, answer in faqs:
        score = len(asked & stems(question)) + 0.25 * len(asked & stems(answer))
        if score > best_score:
            best_score, best_answer = score, answer
    if best_answer is None or best_score < 1:
        return UNKNOWN_REPLY
    return limit_sentences(best_answer)


def split_into_chunks(text: str, parts: int = 3) -> list[str]:
    """Metni kelime sınırlarından yaklaşık eşit parçalara böler (boşluklar korunur)."""
    words = text.split(" ")
    size = max(1, -(-len(words) // parts))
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
        last_user = next((m.content for m in reversed(messages) if m.role == "user"), "")
        reply = choose_reply(last_user, parse_faqs(system))
        for chunk in split_into_chunks(reply):
            await asyncio.sleep(self._delay)
            yield chunk
