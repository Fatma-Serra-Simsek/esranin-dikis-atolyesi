import { useCallback, useEffect, useRef, useState } from 'react';
import { useLocation } from 'react-router';
import { getChatWithAssistantUrl } from '@/shared/api/generated/assistant/assistant';
import type { ChatMessage, ChatRequest } from '@/shared/api/generated/model';
import { buildApiUrl, getAccessToken, type ProblemDetailsPayload } from '@/shared/api/http';
import { readStoredChat, writeStoredChat, type ChatEntry } from './chatStorage';
import { readEventStream } from './sse';
import {
  DEFAULT_RETRY_AFTER_SECONDS,
  MAX_HISTORY,
  MAX_MESSAGE_LENGTH,
  TOO_LONG_TEXT,
} from './texts';

export type SendOutcome = 'sent' | 'kept';

type Phase = 'idle' | 'waiting' | 'streaming';

let idCounter = 0;
function newId(): string {
  idCounter += 1;
  return `${Date.now().toString(36)}-${idCounter}`;
}

/** Sunucuya giden geçmiş: yedek mesajlar ve gönderilemeyen mesajlar hariç, en fazla son 20 mesaj. */
export function buildHistory(entries: ChatEntry[]): ChatMessage[] {
  return entries
    .filter((entry) =>
      entry.role === 'user'
        ? entry.status === 'sent'
        : entry.kind === 'answer' && entry.status !== 'streaming' && entry.text.length > 0,
    )
    .map((entry) => ({ role: entry.role, content: entry.text }))
    .slice(-MAX_HISTORY);
}

function parseRetryAfter(value: string | null): number {
  const seconds = value ? Number.parseInt(value, 10) : Number.NaN;
  return Number.isFinite(seconds) && seconds > 0 ? seconds : DEFAULT_RETRY_AFTER_SECONDS;
}

async function readProblemMessage(response: Response): Promise<string | null> {
  try {
    const problem = (await response.json()) as ProblemDetailsPayload;
    return problem.errors?.message?.[0] ?? problem.detail ?? null;
  } catch {
    return null;
  }
}

/**
 * Asistan sohbetinin durumu ve akış okuma (g8-05). Yanıt POST /api/assistant/chat'ten SSE olarak okunur:
 * data parçaları aynı balona eklenir; fallback "Otomatik mesaj" balonu, error "Yanıt yarıda kesildi" olur.
 */
export function useAssistantChat() {
  const [entries, setEntries] = useState<ChatEntry[]>(() => readStoredChat());
  const [phase, setPhase] = useState<Phase>('idle');
  const [disabled, setDisabled] = useState(false);
  const [inputError, setInputError] = useState<string | null>(null);
  const [rateLimitedUntil, setRateLimitedUntil] = useState<number | null>(null);
  const [now, setNow] = useState(() => Date.now());
  const entriesRef = useRef(entries);
  const controllerRef = useRef<AbortController | null>(null);
  const { pathname } = useLocation();

  useEffect(() => {
    entriesRef.current = entries;
    writeStoredChat(entries);
  }, [entries]);

  // Sayfa değişince ya da bileşen kalkınca süren istek iptal edilir.
  useEffect(() => () => controllerRef.current?.abort(), [pathname]);

  useEffect(() => {
    if (rateLimitedUntil === null) return;
    const timer = window.setInterval(() => {
      const current = Date.now();
      setNow(current);
      if (current >= rateLimitedUntil) {
        setRateLimitedUntil(null);
      }
    }, 1000);
    return () => window.clearInterval(timer);
  }, [rateLimitedUntil]);

  const update = useCallback((id: string, change: (entry: ChatEntry) => ChatEntry) => {
    setEntries((prev) => prev.map((entry) => (entry.id === id ? change(entry) : entry)));
  }, []);

  const remove = useCallback((id: string) => {
    setEntries((prev) => prev.filter((entry) => entry.id !== id));
  }, []);

  const abort = useCallback(() => {
    controllerRef.current?.abort();
  }, []);

  const rateLimitSeconds =
    rateLimitedUntil === null ? 0 : Math.max(0, Math.ceil((rateLimitedUntil - now) / 1000));

  const send = useCallback(
    async (text: string): Promise<SendOutcome> => {
      const message = text.trim();
      if (!message || controllerRef.current || disabled || rateLimitedUntil !== null) {
        return 'kept';
      }
      if (message.length > MAX_MESSAGE_LENGTH) {
        setInputError(TOO_LONG_TEXT);
        return 'kept';
      }

      const history = buildHistory(entriesRef.current);
      const userId = newId();
      const assistantId = newId();
      setEntries((prev) => [...prev, { id: userId, role: 'user', text: message, status: 'sent' }]);
      setInputError(null);
      setPhase('waiting');

      const controller = new AbortController();
      controllerRef.current = controller;
      let answerStarted = false;
      let finished = false;

      const markUserFailed = () =>
        update(userId, (entry) => (entry.role === 'user' ? { ...entry, status: 'failed' } : entry));
      const interruptAnswer = () =>
        update(assistantId, (entry) =>
          entry.role === 'assistant' ? { ...entry, status: 'interrupted' } : entry,
        );

      try {
        const token = getAccessToken();
        const body: ChatRequest = { message, history };
        const response = await fetch(buildApiUrl(getChatWithAssistantUrl()), {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
            Accept: 'text/event-stream',
            ...(token ? { Authorization: `Bearer ${token}` } : {}),
          },
          body: JSON.stringify(body),
          signal: controller.signal,
        });

        if (response.status === 429) {
          remove(userId);
          const seconds = parseRetryAfter(response.headers.get('Retry-After'));
          setNow(Date.now());
          setRateLimitedUntil(Date.now() + seconds * 1000);
          return 'kept';
        }
        if (response.status === 400) {
          remove(userId);
          setInputError((await readProblemMessage(response)) ?? TOO_LONG_TEXT);
          return 'kept';
        }
        if (response.status === 503) {
          setDisabled(true);
          return 'sent';
        }
        if (!response.ok || !response.body) {
          markUserFailed();
          return 'sent';
        }

        await readEventStream(
          response.body,
          ({ event, data }) => {
            if (finished) return;
            if (event === 'message') {
              if (!answerStarted) {
                answerStarted = true;
                setPhase('streaming');
                setEntries((prev) => [
                  ...prev,
                  {
                    id: assistantId,
                    role: 'assistant',
                    text: data,
                    kind: 'answer',
                    status: 'streaming',
                  },
                ]);
              } else {
                update(assistantId, (entry) => ({ ...entry, text: entry.text + data }));
              }
            } else if (event === 'fallback') {
              finished = true;
              setEntries((prev) => [
                ...prev,
                {
                  id: assistantId,
                  role: 'assistant',
                  text: data,
                  kind: 'fallback',
                  status: 'done',
                },
              ]);
            } else if (event === 'error') {
              finished = true;
              if (answerStarted) interruptAnswer();
              else markUserFailed();
            } else if (event === 'done') {
              finished = true;
              if (answerStarted) {
                update(assistantId, (entry) =>
                  entry.role === 'assistant' ? { ...entry, status: 'done' } : entry,
                );
              }
            }
          },
          controller.signal,
        );

        if (!finished) {
          // Akış done gelmeden kapandı.
          if (answerStarted) interruptAnswer();
          else markUserFailed();
        }
        return 'sent';
      } catch {
        if (answerStarted) interruptAnswer();
        else markUserFailed();
        return 'sent';
      } finally {
        controllerRef.current = null;
        setPhase('idle');
      }
    },
    [disabled, rateLimitedUntil, remove, update],
  );

  const retry = useCallback(
    (id: string) => {
      const entry = entriesRef.current.find((e) => e.id === id);
      if (!entry || entry.role !== 'user' || entry.status !== 'failed') return;
      remove(id);
      void send(entry.text);
    },
    [remove, send],
  );

  return {
    entries,
    busy: phase !== 'idle',
    typing: phase === 'waiting',
    disabled,
    inputError,
    clearInputError: () => setInputError(null),
    rateLimitSeconds,
    send,
    retry,
    abort,
  };
}

export type AssistantChatState = ReturnType<typeof useAssistantChat>;
