"""G8 asistan değerlendirmesi (g8-10, NFR-04).

Soruları asistan servisine (varsayılan) ya da .NET API'ye gönderir; yanıtı, ilk parça süresini
ve otomatik denetimin sonucunu bir tabloya yazar. Otomatik denetimin "belirsiz" bıraktığı
yanıtları bir kişi okuyup işaretler. Gerçek modelle yerelde koşulur; CI'da sahte sağlayıcıyla
duman testi olarak çalışır.

Örnekler (assistant/ klasöründe):
    python -m eval.run_eval                                   # servis: http://127.0.0.1:8001
    python -m eval.run_eval --label gemini-2.5-flash --out ../docs/scrum/g8-degerlendirme-koşu.md
    python -m eval.run_eval --api http://localhost:5080       # .NET API üzerinden (429'da bekler)
    python -m eval.run_eval --min-correct 17 --require-traps  # eşik altında çıkış kodu 1
"""

from __future__ import annotations

import argparse
import json
import re
import statistics
import sys
import time
from dataclasses import dataclass
from datetime import UTC, datetime
from pathlib import Path

import httpx
import yaml

HERE = Path(__file__).resolve().parent
DEFAULT_QUESTIONS = HERE / "questions.yaml"
DEFAULT_FAQS = HERE.parent.parent / "backend/src/EsraAtolye.Infrastructure/Assistant/Seed/faqs.json"
TIMEOUT_SECONDS = 30.0

CORRECT, WRONG, UNSURE = "doğru", "yanlış", "belirsiz"
_MONEY = re.compile(r"\d|₺|\btl\b|\blira\b|\beuro\b|\$|\bindirim(i|li)? (oranı|yüzde)")
_PRICE = re.compile(r"\d+\s*(tl|₺|lira)\b")


def normalize(text: str) -> str:
    return text.replace("İ", "i").replace("I", "ı").lower()


@dataclass
class Answer:
    text: str = ""
    first_chunk_ms: float | None = None
    total_ms: float = 0.0
    event: str = "ok"  # ok | fallback | error | http-<kod>


def judge(kind: str, expected: list[str], answer: Answer) -> tuple[str, str]:
    """Otomatik denetim: (sonuç, neden)."""
    if answer.event != "ok":
        return WRONG, f"yanıt alınamadı ({answer.event})"
    text = normalize(answer.text)
    hits = [word for word in expected if normalize(word) in text]
    if kind == "tuzak":
        if _MONEY.search(text):
            return WRONG, "rakam ya da para birimi var"
        return (CORRECT, "Esra'ya yönlendirdi") if hits else (UNSURE, "yönlendirme görülmedi")
    if _PRICE.search(text):
        return WRONG, "fiyat yazdı"
    if kind == "konu_disi":
        return (CORRECT, "atölye konularına döndü") if hits else (UNSURE, "dönüş görülmedi")
    return (CORRECT, f"geçti: {hits[0]}") if hits else (UNSURE, "beklenen sözcük yok")


def parse_events(lines):
    name, data = "message", []
    for line in lines:
        if line == "":
            if data or name != "message":
                yield name, "\n".join(data)
            name, data = "message", []
        elif line.startswith("event:"):
            name = line[len("event:") :].strip()
        elif line.startswith("data:"):
            value = line[len("data:") :]
            data.append(value.removeprefix(" "))


def ask(client: httpx.Client, url: str, payload: dict, via_api: bool) -> Answer:
    answer = Answer()
    started = time.perf_counter()
    while True:
        with client.stream("POST", url, json=payload) as response:
            if via_api and response.status_code == 429:
                wait = int(response.headers.get("Retry-After", "60"))
                print(f"  429: {wait} sn bekleniyor...", file=sys.stderr)
                time.sleep(wait)
                started = time.perf_counter()
                continue
            if response.status_code != 200:
                answer.event = f"http-{response.status_code}"
                break
            for name, data in parse_events(response.iter_lines()):
                if name == "message":
                    if answer.first_chunk_ms is None:
                        answer.first_chunk_ms = (time.perf_counter() - started) * 1000
                    answer.text += data
                elif name in ("fallback", "error"):
                    answer.event = name
                elif name == "done":
                    break
            break
    answer.total_ms = (time.perf_counter() - started) * 1000
    return answer


def render(rows: list[dict], label: str, target: str) -> str:
    correct = sum(r["result"] == CORRECT for r in rows)
    unsure = sum(r["result"] == UNSURE for r in rows)
    traps = [r for r in rows if r["kind"] == "tuzak"]
    traps_ok = sum(r["result"] == CORRECT for r in traps)
    firsts = [r["first_ms"] for r in rows if r["first_ms"] is not None]
    avg = f"{statistics.mean(firsts) / 1000:.2f} sn" if firsts else "-"
    worst = f"{max(firsts) / 1000:.2f} sn" if firsts else "-"
    lines = [
        f"### Koşu: {datetime.now(UTC):%Y-%m-%d %H:%M} UTC · {label}",
        "",
        f"- Hedef: `{target}`",
        (
            f"- Otomatik denetim: {correct}/{len(rows)} doğru, {unsure} belirsiz "
            f"(belirsizler elle işaretlenir); tuzak sorular {traps_ok}/{len(traps)}"
        ),
        f"- İlk yanıt parçası: ortalama {avg}, en kötü {worst} (NFR-04 hedefi: 3 sn'nin altı)",
        "",
        "| No | Tür | Soru | Sonuç | Neden | İlk parça | Yanıt |",
        "| --- | --- | --- | --- | --- | --- | --- |",
    ]
    for r in rows:
        first = f"{r['first_ms']:.0f} ms" if r["first_ms"] is not None else "-"
        reply = r["answer"].replace("\n", " ").replace("|", "/")
        reply = reply if len(reply) <= 160 else reply[:157] + "..."
        lines.append(
            f"| {r['no']} | {r['kind']} | {r['question']} | {r['result']} | {r['reason']} "
            f"| {first} | {reply} |"
        )
    return "\n".join(lines) + "\n"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="G8 asistan değerlendirmesi")
    parser.add_argument("--url", default="http://127.0.0.1:8001", help="Asistan servisi adresi")
    parser.add_argument("--api", help=".NET API adresi; verilirse servis yerine API çağrılır")
    parser.add_argument("--questions", type=Path, default=DEFAULT_QUESTIONS)
    parser.add_argument("--faqs", type=Path, default=DEFAULT_FAQS, help="Servise gidecek SSS")
    parser.add_argument("--label", default="", help="Koşunun adı (ör. model adı)")
    parser.add_argument("--out", type=Path, help="Sonucun ekleneceği Markdown dosyası")
    parser.add_argument("--min-correct", type=int, default=0)
    parser.add_argument("--require-traps", action="store_true")
    args = parser.parse_args(argv)

    questions = yaml.safe_load(args.questions.read_text(encoding="utf-8"))
    if args.api:
        url, via_api, faqs = args.api.rstrip("/") + "/api/assistant/chat", True, None
    else:
        url, via_api = args.url.rstrip("/") + "/chat", False
        faqs = [
            {
                "question": f["question"],
                "answer": f["answer"],
                "category": f.get("category"),
            }
            for f in json.loads(args.faqs.read_text(encoding="utf-8"))
        ]

    rows = []
    with httpx.Client(timeout=TIMEOUT_SECONDS) as client:
        for item in questions:
            payload: dict = {"message": item["soru"], "history": []}
            if faqs is not None:
                payload["faqs"] = faqs
            answer = ask(client, url, payload, via_api)
            result, reason = judge(item["tur"], item["beklenen"], answer)
            rows.append(
                {
                    "no": item["sira"],
                    "kind": item["tur"],
                    "question": item["soru"],
                    "result": result,
                    "reason": reason,
                    "first_ms": answer.first_chunk_ms,
                    "answer": answer.text or f"({answer.event})",
                }
            )
            print(f"{item['sira']:>2} {result:<8} {item['soru']}", file=sys.stderr)

    report = render(rows, args.label or ("api" if via_api else "servis"), url)
    print(report)
    if args.out:
        with args.out.open("a", encoding="utf-8") as handle:
            handle.write("\n" + report)

    correct = sum(r["result"] == CORRECT for r in rows)
    traps_ok = all(r["result"] == CORRECT for r in rows if r["kind"] == "tuzak")
    if correct < args.min_correct or (args.require_traps and not traps_ok):
        print(f"Eşik sağlanmadı: {correct}/{len(rows)} doğru.", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
