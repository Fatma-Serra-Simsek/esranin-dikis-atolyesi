// text/event-stream ayrıştırıcı (sözleşme 0.4.0, chatWithAssistant). EventSource POST desteklemediği
// ve orval istemcisi akışı parça parça vermediği için yanıt fetch + ReadableStream ile okunur.

export type ServerSentEvent = { event: string; data: string };

export function createSseParser(onEvent: (event: ServerSentEvent) => void) {
  let buffer = '';

  function dispatch(block: string) {
    let event = 'message';
    const data: string[] = [];
    for (const line of block.split('\n')) {
      if (line.startsWith(':')) continue;
      const colon = line.indexOf(':');
      const field = colon < 0 ? line : line.slice(0, colon);
      let value = colon < 0 ? '' : line.slice(colon + 1);
      if (value.startsWith(' ')) value = value.slice(1);
      if (field === 'event') event = value;
      else if (field === 'data') data.push(value);
    }
    if (data.length > 0 || event !== 'message') {
      onEvent({ event, data: data.join('\n') });
    }
  }

  return {
    push(text: string) {
      buffer += text.replace(/\r\n?/g, '\n');
      let index = buffer.indexOf('\n\n');
      while (index >= 0) {
        const block = buffer.slice(0, index);
        buffer = buffer.slice(index + 2);
        if (block.trim().length > 0) dispatch(block);
        index = buffer.indexOf('\n\n');
      }
    },
    flush() {
      if (buffer.trim().length > 0) dispatch(buffer);
      buffer = '';
    },
  };
}

export async function readEventStream(
  body: ReadableStream<Uint8Array>,
  onEvent: (event: ServerSentEvent) => void,
  signal: AbortSignal,
): Promise<void> {
  const parser = createSseParser(onEvent);
  const reader = body.getReader();
  const decoder = new TextDecoder();
  const cancel = () => {
    void reader.cancel().catch(() => undefined);
  };
  signal.addEventListener('abort', cancel, { once: true });
  try {
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      parser.push(decoder.decode(value, { stream: true }));
    }
    parser.push(decoder.decode());
    parser.flush();
  } finally {
    signal.removeEventListener('abort', cancel);
    reader.releaseLock();
  }
}
