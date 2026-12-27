// Sohbet penceresinin metinleri (g7-15 tasarım kararları, docs/design/README.md). Demo notu Esra'nın onayına sunulur.

export const ASSISTANT_TITLE = 'Atölye asistanı';
export const ASSISTANT_SUBTITLE = 'Sık sorulan sorulara göre yanıt verir';
export const DEMO_NOTE =
  'Bu asistan demo sürümüdür. Yanıtlar sık sorulan sorulara dayanır; fiyat ve teslim tarihi vermez.';
export const WELCOME_MESSAGE =
  'Merhaba, ben atölyenin asistanıyım. Kumaş bakımı, sipariş ve kargo süreci, özel dikim ve ölçü alma hakkında sorularınızı yanıtlayabilirim.';
export const EXAMPLE_QUESTIONS = [
  'Keten elbise nasıl yıkanır?',
  'Özel dikim nasıl işler?',
  'Ölçülerimi nasıl alırım?',
] as const;
export const FALLBACK_LABEL = 'Otomatik mesaj';
export const INTERRUPTED_TEXT = 'Yanıt yarıda kesildi.';
export const SEND_FAILED_TEXT = 'Gönderilemedi.';
export const RETRY_TEXT = 'Tekrar dene';
export const RATE_LIMIT_TEXT =
  'Çok sık mesaj gönderdiniz. Bir dakika sonra tekrar deneyin; mesajınız silinmedi.';
export const TOO_LONG_TEXT = 'Mesaj en fazla 1000 karakter olabilir.';
export const DISABLED_TITLE = 'Asistan şu an kapalı.';
export const DISABLED_TEXT =
  'Sorularınızı daha sonra sorabilirsiniz. Sitenin geri kalanı çalışmaya devam ediyor.';
export const INPUT_PLACEHOLDER = 'Mesajınızı yazın';
export const INPUT_HINT = 'Enter gönderir, Shift+Enter yeni satır açar.';

export const MAX_MESSAGE_LENGTH = 1000;
export const COUNTER_FROM_LENGTH = 800;
export const MAX_HISTORY = 20;
export const DEFAULT_RETRY_AFTER_SECONDS = 60;
