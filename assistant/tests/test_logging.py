import logging

from app.logging import MASK, MaskingFormatter, mask_pii


def test_email_is_masked():
    assert mask_pii("yazan: ayse.yilmaz+test@ornek.com.tr") == f"yazan: {MASK}"


def test_mobile_phone_numbers_are_masked():
    for phone in ("0532 123 45 67", "+90 532 123 45 67", "05321234567", "(532) 123-45-67"):
        assert MASK in mask_pii(f"tel {phone}"), phone
        assert "123" not in mask_pii(f"tel {phone}"), phone


def test_eleven_digit_number_is_masked():
    assert mask_pii("TC 12345678901 girildi") == f"TC {MASK} girildi"


def test_short_numbers_are_kept():
    assert mask_pii("sure_ms=1234 parca=3") == "sure_ms=1234 parca=3"


def test_formatter_masks_whole_line():
    formatter = MaskingFormatter("%(message)s")
    record = logging.LogRecord("t", logging.ERROR, __file__, 1, "hata %s", ("a@b.co",), None)
    assert formatter.format(record) == f"hata {MASK}"
