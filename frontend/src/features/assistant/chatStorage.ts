// Konuşma sessionStorage'da tutulur: sayfa değişince korunur, sekme kapanınca silinir (g8-05).

export type ChatEntry =
  | { id: string; role: 'user'; text: string; status: 'sent' | 'failed' }
  | {
      id: string;
      role: 'assistant';
      text: string;
      kind: 'answer' | 'fallback';
      status: 'streaming' | 'done' | 'interrupted';
    };

const STORAGE_KEY = 'esra.assistant.chat';

export function readStoredChat(): ChatEntry[] {
  try {
    const raw = window.sessionStorage.getItem(STORAGE_KEY);
    if (!raw) return [];
    const parsed = JSON.parse(raw) as unknown;
    if (!Array.isArray(parsed)) return [];
    // Sayfa yarıda yenilendiyse akış sürüyor görünen yanıt yarıda kesilmiş sayılır.
    return (parsed as ChatEntry[]).map((entry) =>
      entry.role === 'assistant' && entry.status === 'streaming'
        ? { ...entry, status: 'interrupted' }
        : entry,
    );
  } catch {
    return [];
  }
}

export function writeStoredChat(entries: ChatEntry[]): void {
  try {
    window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify(entries));
  } catch {
    // sessionStorage erişilemezse konuşma yalnızca bellekte kalır.
  }
}
