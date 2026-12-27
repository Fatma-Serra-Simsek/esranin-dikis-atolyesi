import type { ReactNode } from 'react';
import type { Quote } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { formatDateTime } from '../custom-order/format';

export type CustomerQuoteCardProps = {
  quote: Quote;
  /** Onay bekleyen teklifte kart vurgulanır (08b). */
  highlighted?: boolean;
  /** Fiyat kartın altındaki düğmeler ve açıklamalar. */
  children?: ReactNode;
};

/** Müşterinin gördüğü son teklif (taslak 08b): fiyat kargo hariçtir. */
export function CustomerQuoteCard({ quote, highlighted, children }: CustomerQuoteCardProps) {
  return (
    <section
      aria-labelledby="customer-quote-title"
      className={cn(
        'space-y-4 rounded-2xl border bg-card p-5 sm:p-6',
        highlighted ? 'border-2 border-primary' : 'border-border',
      )}
    >
      <div className="space-y-1">
        <h2 id="customer-quote-title" className="text-xl font-semibold">
          Esra&apos;nın Teklifi
        </h2>
        <p className="font-heading text-3xl font-semibold text-primary">
          {formatPrice(quote.price)}
        </p>
        <p className="text-sm text-muted-foreground">Kargo hariç; kargo sepette hesaplanır.</p>
      </div>
      <dl className="text-sm">
        <div className="grid grid-cols-[7rem_minmax(0,1fr)] gap-3 border-b border-border py-2.5">
          <dt className="text-muted-foreground">Teslim süresi</dt>
          <dd>{quote.deliveryDays} gün, ödemeden sonra başlar</dd>
        </div>
        <div className="grid grid-cols-[7rem_minmax(0,1fr)] gap-3 border-b border-border py-2.5">
          <dt className="text-muted-foreground">Geçerlilik</dt>
          <dd>{formatDateTime(quote.validUntil)}</dd>
        </div>
      </dl>
      {quote.note ? (
        <p className="border-l-2 border-dashed border-primary pl-3 text-sm text-muted-foreground">
          {quote.note}
        </p>
      ) : null}
      {children}
    </section>
  );
}
