"""Server-Sent Events biçimlendirme (API sözleşmesi 0.4.0, chatWithAssistant)."""


def data(text: str) -> str:
    """Bir yanıt parçası. Satır sonları art arda data: satırlarıyla gönderilir."""
    lines = text.split("\n")
    return "".join(f"data: {line}\n" for line in lines) + "\n"


def event(name: str, text: str = "") -> str:
    return f"event: {name}\n" + data(text)


def done() -> str:
    return event("done")


def error() -> str:
    return event("error")
