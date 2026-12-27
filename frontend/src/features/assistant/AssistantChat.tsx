import { useCallback, useRef, useState } from 'react';
import { MessageCircle } from 'lucide-react';
import { ChatWindow } from './ChatWindow';
import { useAssistantChat } from './useAssistantChat';

/**
 * Mağaza sayfalarındaki "Sohbet" düğmesi ve asistan penceresi (g8-05, taslak 13). StorefrontLayout'ta
 * durduğu için sayfa değişince pencere ve konuşma korunur; Esra paneli ve admin panelinde yoktur.
 */
export function AssistantChat() {
  const [open, setOpen] = useState(false);
  const launcherRef = useRef<HTMLButtonElement>(null);
  const chat = useAssistantChat();
  const { abort } = chat;

  const close = useCallback(() => {
    abort();
    setOpen(false);
    // Pencere kapanınca odak düğmeye döner.
    window.requestAnimationFrame(() => launcherRef.current?.focus());
  }, [abort]);

  return (
    <>
      {open ? null : (
        <button
          ref={launcherRef}
          type="button"
          onClick={() => setOpen(true)}
          aria-haspopup="dialog"
          className="fixed right-4 bottom-4 z-40 flex h-14 items-center gap-2 rounded-full bg-primary px-5 text-base font-semibold text-primary-foreground shadow-lg transition-colors hover:bg-primary-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring sm:right-6 sm:bottom-6"
        >
          <MessageCircle className="size-5" aria-hidden="true" />
          Sohbet
        </button>
      )}
      {open ? <ChatWindow chat={chat} onClose={close} /> : null}
    </>
  );
}
