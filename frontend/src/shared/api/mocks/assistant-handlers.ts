import { delay, http, HttpResponse } from 'msw';
import type { ChatRequest } from '../generated/model';

// Asistan sohbetinin sahte API'si (g8-05). Yanıt gerçek uç gibi text/event-stream olarak parça parça
// akar. Mesajdaki sözcüklere göre bütün durumlar elle denenebilir:
//   "fiyat"  → fiyat sorusu yönlendirmesi      "yedek"  → event: fallback (otomatik mesaj)
//   "kapalı" → 503 Asistan şu an kapalı         "sınır"  → 429, Retry-After: 5
//   "kesil"  → yanıt yarıda kesilir (event: error)
// Bunların dışında yanıtlar aşağıdaki örnek SSS'den seçilir.

const ANSWERS: Array<{ keywords: string[]; answer: string }> = [
  {
    keywords: ['keten', 'yıka'],
    answer:
      'Keten elbisenizi 30 derecede, ters çevirerek yıkayın. Sıkmadan asarak kurutun ve hafif nemliyken ütüleyin.',
  },
  {
    keywords: ['özel dikim', 'teklif'],
    answer:
      'Özel Dikim sayfasında modeli, seçenekleri ve kumaşı seçip ölçülerinizi girersiniz. Esra talebinizi inceleyip teklif verir. Teklifi onaylayıp sepete ekleyince ödeme yaparsınız ve dikim başlar.',
  },
  {
    keywords: ['ölçü'],
    answer:
      'Ölçülerinizi mezurayla, ince bir kıyafetin üzerinden alın. Göğüs çevresini göğsün en dolgun yerinden, mezura yere paralel olacak şekilde ölçün.',
  },
  {
    keywords: ['kargo', 'sipariş'],
    answer:
      'Giriş yaptıktan sonra Siparişlerim sayfasında siparişinizin durumunu görebilirsiniz. Kargoya verildiğinde takip numarası da orada görünür.',
  },
];
const PRICE_REPLY = 'Bu konuda kesin bilgiyi Esra verir; özel dikim için teklif isteyebilirsiniz.';
const UNKNOWN_REPLY =
  'Bu konuda bilgim yok. Bu konuda Esra size yardımcı olur; özel dikimle ilgiliyse teklif talebinizde belirtebilirsiniz.';
const FALLBACK = 'Şu an sorunuza yanıt veremiyorum. Lütfen birkaç dakika sonra tekrar deneyin.';

function lower(text: string): string {
  return text.toLocaleLowerCase('tr-TR');
}

function chooseAnswer(message: string): string {
  const text = lower(message);
  if (text.includes('fiyat') || text.includes('kaç tl') || text.includes('kaç lira')) {
    return PRICE_REPLY;
  }
  return (
    ANSWERS.find((item) => item.keywords.some((k) => text.includes(k)))?.answer ?? UNKNOWN_REPLY
  );
}

function frame(text: string, event?: string): string {
  const data = text
    .split('\n')
    .map((line) => `data: ${line}\n`)
    .join('');
  return `${event ? `event: ${event}\n` : ''}${data}\n`;
}

function chunks(text: string): string[] {
  const words = text.split(' ');
  const size = Math.max(1, Math.ceil(words.length / 4));
  const parts: string[] = [];
  for (let i = 0; i < words.length; i += size) {
    const piece = words.slice(i, i + size).join(' ');
    parts.push(i + size < words.length ? `${piece} ` : piece);
  }
  return parts;
}

function streamResponse(frames: string[], firstDelayMs = 700, stepMs = 250, breakAfter?: number) {
  const encoder = new TextEncoder();
  const stream = new ReadableStream<Uint8Array>({
    async start(controller) {
      await delay(firstDelayMs);
      for (let i = 0; i < frames.length; i += 1) {
        if (breakAfter !== undefined && i === breakAfter) {
          controller.error(new Error('Sahte akış kesildi.'));
          return;
        }
        controller.enqueue(encoder.encode(frames[i]));
        await delay(stepMs);
      }
      controller.close();
    },
  });
  return new HttpResponse(stream, {
    headers: { 'Content-Type': 'text/event-stream; charset=utf-8', 'Cache-Control': 'no-cache' },
  });
}

function problem(status: number, title: string, detail: string, headers?: Record<string, string>) {
  return HttpResponse.json(
    { type: 'about:blank', title, status, detail },
    { status, headers: { 'Content-Type': 'application/problem+json', ...headers } },
  );
}

export const assistantHandlers = [
  http.post<never, ChatRequest>('*/api/assistant/chat', async ({ request }) => {
    const body = await request.json();
    const message = typeof body.message === 'string' ? body.message.trim() : '';

    if (message.length === 0 || message.length > 1000) {
      return HttpResponse.json(
        {
          type: 'about:blank',
          title: 'Doğrulama hatası',
          status: 400,
          detail: 'Gönderilen bilgilerde hata var.',
          errors: {
            message: [
              message.length === 0 ? 'Mesaj boş olamaz.' : 'Mesaj en fazla 1000 karakter olabilir.',
            ],
          },
        },
        { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
      );
    }

    const text = lower(message);
    if (text.includes('kapalı')) {
      await delay(400);
      return problem(503, 'Hizmet kullanılamıyor', 'Asistan şu an kapalı.');
    }
    if (text.includes('sınır')) {
      await delay(300);
      return problem(
        429,
        'Çok fazla istek',
        'Çok sık mesaj gönderdiniz. Bir dakika sonra tekrar deneyin.',
        {
          'Retry-After': '5',
        },
      );
    }
    if (text.includes('yedek')) {
      return streamResponse([frame(FALLBACK, 'fallback'), frame('', 'done')], 1500);
    }
    if (text.includes('kesil')) {
      const parts = chunks(chooseAnswer('ölçü'))
        .slice(0, 2)
        .map((part) => frame(part));
      return streamResponse([...parts, frame('', 'error'), frame('', 'done')]);
    }

    const parts = chunks(chooseAnswer(message)).map((part) => frame(part));
    return streamResponse([...parts, frame('', 'done')]);
  }),
];
