"""Log ayarları ve kişisel veri maskeleme.

Mesaj metinleri loglanmaz. Yine de bir hata metnine kişisel veri karışırsa e-posta, telefon
numarası ve 11 haneli sayılar (ör. T.C. kimlik no) maskelenir.
"""

import logging
import re

MASK = "***"

_PATTERNS = (
    re.compile(r"[\w.+-]+@[\w-]+(?:\.[\w-]+)+"),
    re.compile(r"(?<!\d)\d{11}(?!\d)"),
    re.compile(r"(?<![\w+])(?:\+?90[\s-]?)?\(?0?5\d{2}\)?[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?!\d)"),
    re.compile(r"(?<![\w+])\(?0\d{3}\)?[\s-]\d{3}[\s-]\d{2}[\s-]\d{2}(?!\d)"),
)


def mask_pii(text: str) -> str:
    for pattern in _PATTERNS:
        text = pattern.sub(MASK, text)
    return text


class MaskingFormatter(logging.Formatter):
    """Biçimlenmiş log satırının tamamını (istisna metni dahil) maskeler."""

    def format(self, record: logging.LogRecord) -> str:
        return mask_pii(super().format(record))


def configure_logging(level: str) -> None:
    handler = logging.StreamHandler()
    handler.setFormatter(MaskingFormatter("%(asctime)s %(levelname)s %(name)s %(message)s"))
    root = logging.getLogger()
    root.handlers = [handler]
    root.setLevel(level.upper())
