import { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';
import { Badge } from '@/shared/ui/badge';
import { ChatInput } from './ChatInput';
import { MessageList } from './MessageList';
import type { AssistantChatState } from './useAssistantChat';
import { ASSISTANT_SUBTITLE, ASSISTANT_TITLE, DISABLED_TEXT, DISABLED_TITLE } from './texts';

type ChatWindowProps = {
  chat: AssistantChatState;
  onClose: () => void;
};

const MOBILE_QUERY = '(max-width: 639px)';

export function ChatWindow({ chat, onClose }: ChatWindowProps) {
  const [draft, setDraft] = useState('');
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const { send, clearInputError } = chat;

  useEffect(() => {
    textareaRef.current?.focus();
  }, []);

  // Mobilde pencere tam ekrandır; arkadaki sayfa kaymaz.
  useEffect(() => {
    if (!window.matchMedia(MOBILE_QUERY).matches) return;
    const previous = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    return () => {
      document.body.style.overflow = previous;
    };
  }, []);

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') onClose();
    }
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [onClose]);

  async function submit(text: string) {
    setDraft('');
    const outcome = await send(text);
    if (outcome === 'kept') {
      // 429 ve 400'de mesaj kutuda kalır.
      setDraft((current) => (current.length === 0 ? text : current));
    }
    textareaRef.current?.focus();
  }

  const canAsk = !chat.busy && !chat.disabled && chat.rateLimitSeconds === 0;

  return (
    <section
      role="dialog"
      aria-labelledby="assistant-title"
      className="fixed inset-0 z-50 flex flex-col bg-background sm:inset-auto sm:right-6 sm:bottom-6 sm:h-[640px] sm:max-h-[calc(100dvh-3rem)] sm:w-[400px] sm:overflow-hidden sm:rounded-2xl sm:border sm:border-border sm:shadow-lg"
    >
      <header className="flex items-start gap-3 border-b border-border bg-card px-4 py-3">
        <span
          aria-hidden="true"
          className="flex size-10 shrink-0 items-center justify-center rounded-full bg-secondary font-heading text-lg text-primary"
        >
          E
        </span>
        <div className="min-w-0 flex-1">
          <div className="flex items-center gap-2">
            <h2 id="assistant-title" className="font-heading text-lg leading-tight font-semibold">
              {ASSISTANT_TITLE}
            </h2>
            <Badge variant="accent">Demo</Badge>
          </div>
          <p className="text-xs text-muted-foreground">{ASSISTANT_SUBTITLE}</p>
        </div>
        <button
          type="button"
          onClick={onClose}
          className="flex items-center gap-1 rounded-md px-2 py-1.5 text-sm font-medium text-foreground hover:bg-muted focus-visible:outline-2 focus-visible:outline-ring"
        >
          <X className="size-4" aria-hidden="true" />
          Kapat
        </button>
      </header>

      <MessageList
        entries={chat.entries}
        typing={chat.typing}
        canAsk={canAsk}
        onAsk={(question) => void submit(question)}
        onRetry={chat.retry}
      />

      {chat.disabled ? (
        <div className="border-t border-border bg-card px-4 py-4 text-sm" role="status">
          <p className="font-semibold text-foreground">{DISABLED_TITLE}</p>
          <p className="mt-1 text-muted-foreground">{DISABLED_TEXT}</p>
        </div>
      ) : (
        <ChatInput
          value={draft}
          onChange={(value) => {
            setDraft(value);
            if (chat.inputError) clearInputError();
          }}
          onSend={() => void submit(draft)}
          busy={chat.busy}
          rateLimitSeconds={chat.rateLimitSeconds}
          serverError={chat.inputError}
          textareaRef={textareaRef}
        />
      )}
    </section>
  );
}
