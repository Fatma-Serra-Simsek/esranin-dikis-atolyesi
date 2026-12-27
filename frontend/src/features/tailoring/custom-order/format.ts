const dateTimeFormatter = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric',
  month: 'long',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});

const shortDateTimeFormatter = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
});

const dateFormatter = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric',
  month: 'long',
  year: 'numeric',
});

/** "25 Aralık 2026 16:40" */
export function formatDateTime(value: string): string {
  return dateTimeFormatter.format(new Date(value));
}

/** "25 Ara 16:40" (tablolar için). */
export function formatShortDateTime(value: string): string {
  return shortDateTimeFormatter.format(new Date(value));
}

/** "25 Aralık 2026" */
export function formatLongDate(value: string): string {
  return dateFormatter.format(new Date(value));
}

const HOUR_MS = 60 * 60 * 1000;
export const RESPONSE_TARGET_HOURS = 24;

/** Talep zamanından bu yana geçen süre: "40 dakika", "5 saat", "1 gün 6 saat". */
export function formatWaitingTime(createdAt: string, now: number = Date.now()): string {
  const elapsed = Math.max(0, now - new Date(createdAt).getTime());
  const minutes = Math.floor(elapsed / 60000);
  if (minutes < 60) return minutes <= 1 ? '1 dakika' : `${minutes} dakika`;
  const hours = Math.floor(elapsed / HOUR_MS);
  if (hours < 24) return `${hours} saat`;
  const days = Math.floor(hours / 24);
  const rest = hours % 24;
  return rest > 0 ? `${days} gün ${rest} saat` : `${days} gün`;
}

/** BR-02: talep 24 saatten uzun süredir teklif bekliyor mu? */
export function isOverResponseTarget(createdAt: string, now: number = Date.now()): boolean {
  return now - new Date(createdAt).getTime() > RESPONSE_TARGET_HOURS * HOUR_MS;
}
