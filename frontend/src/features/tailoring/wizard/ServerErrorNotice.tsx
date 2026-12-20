import type { CustomDesignState } from './state';

/** Teklif talebinden dönen, bu adıma ait sunucu hatalarını gösterir (g6-15). */
export function ServerErrorNotice({
  errors,
  prefix,
}: {
  errors: CustomDesignState['serverErrors'];
  prefix: string;
}) {
  const messages = Object.entries(errors)
    .filter(([key]) => key.startsWith(prefix))
    .flatMap(([, list]) => list);
  if (messages.length === 0) return null;
  return (
    <div role="alert" className="rounded-lg bg-warning/10 px-3 py-2 text-sm text-warning">
      {messages.map((message) => (
        <p key={message}>{message}</p>
      ))}
    </div>
  );
}
