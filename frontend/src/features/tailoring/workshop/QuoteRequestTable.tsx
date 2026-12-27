import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import type { WorkshopCustomOrderSummary } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/shared/ui/table';
import { formatWaitingTime, isOverResponseTarget } from '../custom-order/format';

export type QuoteRequestTableProps = {
  items: WorkshopCustomOrderSummary[];
  /** "waiting": Bekleme süresi sütunu (Bekleyenler); "price": Fiyat sütunu (Verilen teklifler). */
  mode: 'waiting' | 'price';
};

const MINUTE = 60 * 1000;

/** Teklif talepleri tablosu (taslak 17a). 24 saati geçen bekleyen talep vurgulanır (BR-02). */
export function QuoteRequestTable({ items, mode }: QuoteRequestTableProps) {
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), MINUTE);
    return () => window.clearInterval(timer);
  }, []);

  return (
    <div className="overflow-x-auto rounded-xl border border-border bg-card">
      <Table>
        <TableHeader>
          <TableRow className="bg-muted/60">
            <TableHead>Talep no</TableHead>
            <TableHead>Müşteri</TableHead>
            <TableHead>Model</TableHead>
            <TableHead>Kumaş</TableHead>
            <TableHead className={mode === 'price' ? 'text-right' : undefined}>
              {mode === 'waiting' ? 'Bekleme süresi' : 'Fiyat'}
            </TableHead>
            <TableHead className="text-right">İşlem</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((item) => {
            const overdue = mode === 'waiting' && isOverResponseTarget(item.createdAt, now);
            return (
              <TableRow
                key={item.id}
                className={cn(overdue && 'bg-warning/10 hover:bg-warning/15')}
              >
                <TableCell className="font-semibold whitespace-nowrap">{item.orderNo}</TableCell>
                <TableCell className="min-w-32">{item.customerName}</TableCell>
                <TableCell>{item.templateName}</TableCell>
                <TableCell className="min-w-32 text-muted-foreground">{item.fabricName}</TableCell>
                {mode === 'waiting' ? (
                  <TableCell className="whitespace-nowrap">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className={cn(overdue && 'font-medium text-warning')}>
                        {formatWaitingTime(item.createdAt, now)}
                      </span>
                      {overdue ? <Badge variant="warning">24 saati geçti</Badge> : null}
                    </div>
                  </TableCell>
                ) : (
                  <TableCell className="text-right font-medium whitespace-nowrap">
                    {item.latestQuotePrice != null ? formatPrice(item.latestQuotePrice) : '—'}
                  </TableCell>
                )}
                <TableCell className="text-right">
                  <Button asChild size="sm" variant={mode === 'waiting' ? 'default' : 'outline'}>
                    <Link
                      to={`/panel/ozel-siparis/${item.id}`}
                      aria-label={`${item.orderNo} talebini incele`}
                    >
                      İncele
                    </Link>
                  </Button>
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
    </div>
  );
}
