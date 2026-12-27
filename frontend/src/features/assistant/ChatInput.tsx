import { useEffect, type KeyboardEvent } from 'react';
import { Button } from '@/shared/ui/button';
import { cn } from '@/shared/lib/utils';
import {
  COUNTER_FROM_LENGTH,
  INPUT_HINT,
  INPUT_PLACEHOLDER,
  MAX_MESSAGE_LENGTH,
  RATE_LIMIT_TEXT,
  TOO_LONG_TEXT,
} from './texts';

type ChatInputProps = {
  value: string;
  onChange: (value: string) => void;
  onSend: () => void;
  busy: boolean;
  rateLimitSeconds: number;
  serverError: string | null;
  textareaRef: React.RefObject<HTMLTextAreaElement | null>;
};

const MAX_HEIGHT_PX = 120;

export function ChatInput({
  value,
  onChange,
  onSend,
  busy,
  rateLimitSeconds,
  serverError,
  textareaRef,
}: ChatInputProps) {
  const length = value.length;
  const tooLong = length > MAX_MESSAGE_LENGTH;
  const rateLimited = rateLimitSeconds > 0;
  const error = tooLong ? TOO_LONG_TEXT : serverError;
  const canSend = value.trim().length > 0 && !tooLong && !busy && !rateLimited;

  // Alan içeriğe göre en fazla 120 px'e kadar uzar.
  useEffect(() => {
    const element = textareaRef.current;
    if (!element) return;
    element.style.height = 'auto';
    element.style.height = `${Math.min(element.scrollHeight, MAX_HEIGHT_PX)}px`;
  }, [value, textareaRef]);

  function handleKeyDown(event: KeyboardEvent<HTMLTextAreaElement>) {
    if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault();
      if (canSend) onSend();
    }
  }

  return (
    <div className="border-t border-border bg-card px-4 pt-3 pb-3">
      {rateLimited ? (
        <p role="alert" className="mb-2 rounded-lg bg-warning/10 px-3 py-2 text-sm text-warning">
          {RATE_LIMIT_TEXT}
        </p>
      ) : null}
      <form
        className="flex items-end gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          if (canSend) onSend();
        }}
      >
        <label htmlFor="assistant-message" className="sr-only">
          Mesajınız
        </label>
        <textarea
          id="assistant-message"
          ref={textareaRef}
          rows={1}
          value={value}
          onChange={(event) => onChange(event.target.value)}
          onKeyDown={handleKeyDown}
          placeholder={INPUT_PLACEHOLDER}
          aria-invalid={error ? true : undefined}
          aria-describedby="assistant-message-hint assistant-message-error"
          className={cn(
            'max-h-[120px] min-h-11 flex-1 resize-none rounded-lg border border-input bg-card px-3 py-2.5 text-base leading-snug outline-none placeholder:text-muted-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 md:text-sm',
            error &&
              'border-destructive focus-visible:border-destructive focus-visible:ring-destructive/20',
          )}
        />
        <Button
          type="submit"
          size="lg"
          variant={canSend ? 'default' : 'secondary'}
          disabled={!canSend}
        >
          Gönder
        </Button>
      </form>
      <div className="mt-1.5 flex items-start justify-between gap-3 text-xs">
        <p id="assistant-message-error" className="text-destructive" aria-live="polite">
          {error ?? ''}
        </p>
        {length > COUNTER_FROM_LENGTH ? (
          <p
            className={cn(
              'shrink-0 tabular-nums',
              tooLong ? 'text-destructive' : 'text-muted-foreground',
            )}
          >
            {length}/{MAX_MESSAGE_LENGTH}
          </p>
        ) : null}
      </div>
      <p id="assistant-message-hint" className="text-xs text-muted-foreground">
        {INPUT_HINT}
      </p>
    </div>
  );
}
