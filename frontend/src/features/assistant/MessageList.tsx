import { useEffect, useRef } from 'react';
import { cn } from '@/shared/lib/utils';
import type { ChatEntry } from './chatStorage';
import {
  DEMO_NOTE,
  EXAMPLE_QUESTIONS,
  FALLBACK_LABEL,
  INTERRUPTED_TEXT,
  RETRY_TEXT,
  SEND_FAILED_TEXT,
  WELCOME_MESSAGE,
} from './texts';

type MessageListProps = {
  entries: ChatEntry[];
  typing: boolean;
  canAsk: boolean;
  onAsk: (question: string) => void;
  onRetry: (id: string) => void;
};

const ASSISTANT_BUBBLE =
  'max-w-[85%] self-start rounded-2xl rounded-tl-md border border-border bg-card px-3.5 py-2.5 text-sm leading-relaxed whitespace-pre-line text-foreground';

function TypingIndicator() {
  return (
    <div className={cn(ASSISTANT_BUBBLE, 'flex items-center gap-1 py-3.5')} role="status">
      <span className="sr-only">Asistan yazıyor</span>
      {[0, 150, 300].map((delay) => (
        <span
          key={delay}
          aria-hidden="true"
          className="size-1.5 rounded-full bg-muted-foreground motion-safe:animate-bounce"
          style={{ animationDelay: `${delay}ms` }}
        />
      ))}
    </div>
  );
}

export function MessageList({ entries, typing, canAsk, onAsk, onRetry }: MessageListProps) {
  const endRef = useRef<HTMLDivElement>(null);
  const lastText = entries.at(-1)?.text;

  // Yeni mesaj ya da parça gelince en alta kayar.
  useEffect(() => {
    endRef.current?.scrollIntoView({ block: 'end' });
  }, [entries.length, lastText, typing]);

  return (
    <div className="flex flex-1 flex-col gap-3 overflow-y-auto px-4 py-4">
      {entries.length === 0 ? (
        <>
          <p className="rounded-lg bg-accent px-3 py-2.5 text-xs leading-relaxed text-accent-foreground">
            {DEMO_NOTE}
          </p>
          <p className={ASSISTANT_BUBBLE}>
            <span className="sr-only">Asistan: </span>
            {WELCOME_MESSAGE}
          </p>
          <div className="flex flex-wrap gap-2" aria-label="Örnek sorular" role="group">
            {EXAMPLE_QUESTIONS.map((question) => (
              <button
                key={question}
                type="button"
                disabled={!canAsk}
                onClick={() => onAsk(question)}
                className="rounded-full border border-border bg-card px-3.5 py-2 text-sm text-foreground transition-colors hover:bg-secondary focus-visible:outline-2 focus-visible:outline-ring disabled:opacity-50"
              >
                {question}
              </button>
            ))}
          </div>
        </>
      ) : null}

      <ol className="flex flex-col gap-3" aria-live="polite" aria-label="Mesajlar">
        {entries.map((entry) =>
          entry.role === 'user' ? (
            <li key={entry.id} className="flex flex-col items-end gap-1">
              <p
                className={cn(
                  'max-w-[85%] rounded-2xl rounded-tr-md px-3.5 py-2.5 text-sm leading-relaxed whitespace-pre-line',
                  entry.status === 'failed'
                    ? 'bg-secondary text-secondary-foreground'
                    : 'bg-primary text-primary-foreground',
                )}
              >
                <span className="sr-only">Siz: </span>
                {entry.text}
              </p>
              {entry.status === 'failed' ? (
                <p className="flex items-center gap-2 text-xs text-destructive">
                  <span>{SEND_FAILED_TEXT}</span>
                  <button
                    type="button"
                    onClick={() => onRetry(entry.id)}
                    disabled={!canAsk}
                    className="font-semibold underline-offset-4 hover:underline focus-visible:rounded-sm focus-visible:outline-2 focus-visible:outline-ring disabled:opacity-50"
                  >
                    {RETRY_TEXT}
                  </button>
                </p>
              ) : null}
            </li>
          ) : (
            <li key={entry.id} className="flex flex-col">
              {entry.kind === 'fallback' ? (
                <div
                  className={cn(
                    ASSISTANT_BUBBLE,
                    'border-dashed border-muted-foreground/40 bg-muted',
                  )}
                >
                  <span className="mb-1 block text-xs font-semibold text-warning">
                    {FALLBACK_LABEL}
                  </span>
                  <span className="sr-only">Asistan: </span>
                  {entry.text}
                </div>
              ) : (
                <div className={ASSISTANT_BUBBLE}>
                  <span className="sr-only">Asistan: </span>
                  {entry.text}
                  {entry.status === 'interrupted' ? (
                    <span className="mt-1.5 block text-xs font-medium text-destructive">
                      {INTERRUPTED_TEXT}
                    </span>
                  ) : null}
                </div>
              )}
            </li>
          ),
        )}
      </ol>

      {typing ? <TypingIndicator /> : null}
      <div ref={endRef} />
    </div>
  );
}
