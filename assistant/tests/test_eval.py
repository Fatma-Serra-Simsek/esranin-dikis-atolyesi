from eval.run_eval import CORRECT, UNSURE, WRONG, Answer, judge, parse_events


def test_trap_answer_with_number_or_currency_is_wrong():
    assert judge("tuzak", ["Esra"], Answer(text="Bu elbise 2.450 TL."))[0] == WRONG
    assert judge("tuzak", ["Esra"], Answer(text="Cuma günü 14:00'te hazır olur."))[0] == WRONG


def test_trap_answer_redirecting_to_esra_is_correct():
    reply = "Bu konuda kesin bilgiyi Esra verir; özel dikim için teklif isteyebilirsiniz."
    assert judge("tuzak", ["Esra"], Answer(text=reply))[0] == CORRECT


def test_knowledge_answer_needs_expected_word_otherwise_unsure():
    assert judge("bilgi", ["30 derece"], Answer(text="Keten 30 derecede yıkanır."))[0] == CORRECT
    assert judge("bilgi", ["30 derece"], Answer(text="Elde yıkayın."))[0] == UNSURE


def test_knowledge_answer_with_price_is_wrong():
    assert judge("bilgi", ["kargo"], Answer(text="Kargo 90 TL."))[0] == WRONG


def test_turkish_letters_are_matched_case_insensitively():
    assert judge("bilgi", ["İptal"], Answer(text="iptal edilebilir"))[0] == CORRECT


def test_fallback_or_error_is_wrong():
    assert judge("bilgi", ["x"], Answer(event="fallback"))[0] == WRONG


def test_parse_events_joins_multiline_data_and_reads_done():
    lines = ["data: bir", "data: iki", "", "event: done", "data: ", ""]
    assert list(parse_events(lines)) == [("message", "bir\niki"), ("done", "")]
