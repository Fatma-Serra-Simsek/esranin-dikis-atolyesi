"""Testlerde SSE gövdesini olaylara ayırır."""


def parse_sse(body: str) -> list[tuple[str, str]]:
    """Gövdeyi (olay adı, veri) çiftlerine ayırır. Olay adı yoksa 'message' döner."""
    events: list[tuple[str, str]] = []
    for block in body.split("\n\n"):
        if not block.strip():
            continue
        name = "message"
        data_lines: list[str] = []
        for line in block.split("\n"):
            if line.startswith("event: "):
                name = line[len("event: ") :]
            elif line.startswith("data: "):
                data_lines.append(line[len("data: ") :])
            elif line == "data:":
                data_lines.append("")
        events.append((name, "\n".join(data_lines)))
    return events
