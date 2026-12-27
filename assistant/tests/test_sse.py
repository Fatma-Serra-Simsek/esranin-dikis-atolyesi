from app import sse
from tests.sse_helpers import parse_sse


def test_multiline_chunk_is_sent_as_consecutive_data_lines():
    assert sse.data("bir\niki") == "data: bir\ndata: iki\n\n"
    assert parse_sse(sse.data("bir\niki")) == [("message", "bir\niki")]


def test_done_event_has_empty_data():
    assert sse.done() == "event: done\ndata: \n\n"
