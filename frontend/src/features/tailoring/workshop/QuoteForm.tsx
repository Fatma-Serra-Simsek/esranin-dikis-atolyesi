import { useState } from 'react';
import { zodResolver } from '@hookform/resolvers/zod';
import { useQueryClient } from '@tanstack/react-query';
import { Controller, useForm } from 'react-hook-form';
import { toast } from 'sonner';
import {
  MoneyInput,
  applyServerErrors,
  formatMoneyInput,
  parseMoney,
} from '@/features/catalog/workshop/shared';
import {
  getGetWorkshopCustomOrderQueryKey,
  getListWorkshopQuoteRequestsQueryKey,
  useCreateWorkshopQuote,
} from '@/shared/api/generated/tailoring/tailoring';
import type { WorkshopCustomOrderDetail } from '@/shared/api/generated/model';
import { isApiError } from '@/shared/api/http';
import { formatPrice } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { Textarea } from '@/shared/ui/textarea';
import { latestQuote } from '../custom-order/design';
import { formatDateTime } from '../custom-order/format';
import { quoteFormSchema, type QuoteFormValues } from './quoteFormSchema';

const FORM_FIELDS = ['price', 'deliveryDays', 'note'] as const;

export type QuoteFormProps = {
  order: WorkshopCustomOrderDetail;
};

/** Esra'nın fiyat formu (taslak 17b). Quoted durumunda teklifi yeniler; en son teklif geçerlidir. */
export function QuoteForm({ order }: QuoteFormProps) {
  const queryClient = useQueryClient();
  const createQuote = useCreateWorkshopQuote();
  const [conflict, setConflict] = useState<string | null>(null);
  const current = order.status === 'Quoted' ? latestQuote(order) : undefined;

  const {
    control,
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<QuoteFormValues>({
    resolver: zodResolver(quoteFormSchema),
    defaultValues: {
      price: current ? formatMoneyInput(current.price) : '',
      deliveryDays: current ? String(current.deliveryDays) : '',
      note: current?.note ?? '',
    },
  });

  const refresh = () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getListWorkshopQuoteRequestsQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getGetWorkshopCustomOrderQueryKey(order.id) }),
    ]);

  const onSubmit = (values: QuoteFormValues) => {
    setConflict(null);
    const note = values.note.trim();
    createQuote.mutate(
      {
        id: order.id,
        data: {
          price: parseMoney(values.price) ?? 0,
          deliveryDays: Number(values.deliveryDays),
          note: note ? note : null,
        },
      },
      {
        onSuccess: () => {
          toast.success('Teklif gönderildi.');
          void refresh();
        },
        onError: (error) => {
          if (isApiError(error) && (error.status === 409 || error.status === 404)) {
            setConflict(error.detail ?? error.title);
            void refresh();
            return;
          }
          applyServerErrors(error, setError, FORM_FIELDS);
        },
      },
    );
  };

  const busy = createQuote.isPending;
  const title = current ? 'Teklifi yenile' : 'Fiyat Teklifi';

  return (
    <section
      aria-labelledby="quote-form-title"
      className="space-y-4 rounded-xl border border-border bg-card p-5 sm:p-6"
    >
      <h2 id="quote-form-title" className="text-xl font-semibold">
        {title}
      </h2>

      {current ? (
        <div className="space-y-1 rounded-lg bg-muted px-3 py-2.5 text-sm">
          <p className="font-medium">
            Mevcut teklif: {formatPrice(current.price)} · {current.deliveryDays} gün
          </p>
          <p className="text-muted-foreground">
            Verildi: {formatDateTime(current.createdAt)} · Geçerlilik sonu:{' '}
            {formatDateTime(current.validUntil)}
          </p>
        </div>
      ) : null}

      {conflict ? (
        <p role="alert" className="rounded-lg bg-destructive/10 px-3 py-2 text-sm text-destructive">
          {conflict}
        </p>
      ) : null}

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="space-y-1.5">
            <Label htmlFor="quote-price">Fiyat</Label>
            <div className="relative">
              <Controller
                control={control}
                name="price"
                render={({ field }) => (
                  <MoneyInput
                    id="quote-price"
                    value={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                    disabled={busy}
                    placeholder="0,00"
                    className="pr-10"
                    aria-invalid={Boolean(errors.price)}
                    aria-describedby="quote-price-hint"
                  />
                )}
              />
              <span className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-sm text-muted-foreground">
                TL
              </span>
            </div>
            {errors.price?.message ? (
              <p className="text-xs text-destructive">{errors.price.message}</p>
            ) : null}
          </div>

          <div className="space-y-1.5">
            <Label htmlFor="quote-days">Teslim süresi</Label>
            <div className="relative">
              <Input
                id="quote-days"
                inputMode="numeric"
                placeholder="14"
                className="pr-12"
                disabled={busy}
                aria-invalid={Boolean(errors.deliveryDays)}
                {...register('deliveryDays')}
              />
              <span className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-sm text-muted-foreground">
                gün
              </span>
            </div>
            {errors.deliveryDays?.message ? (
              <p className="text-xs text-destructive">{errors.deliveryDays.message}</p>
            ) : null}
          </div>
        </div>

        <p
          id="quote-price-hint"
          className="rounded-lg bg-accent px-3 py-2 text-sm text-accent-foreground"
        >
          <span className="font-semibold">Kargo hariç;</span> kargo sepette hesaplanır.
        </p>

        <div className="space-y-1.5">
          <Label htmlFor="quote-note">
            Müşteriye not <span className="font-normal text-muted-foreground">(isteğe bağlı)</span>
          </Label>
          <Textarea id="quote-note" rows={3} disabled={busy} {...register('note')} />
          {errors.note?.message ? (
            <p className="text-xs text-destructive">{errors.note.message}</p>
          ) : null}
        </div>

        <Button type="submit" size="lg" className="w-full" disabled={busy}>
          {busy ? 'Gönderiliyor...' : current ? 'Teklifi Yenile' : 'Teklifi Gönder'}
        </Button>
      </form>

      <p className="text-sm text-muted-foreground">
        Geçerlilik sonu, site ayarlarındaki süreye göre hesaplanır.
      </p>
    </section>
  );
}
