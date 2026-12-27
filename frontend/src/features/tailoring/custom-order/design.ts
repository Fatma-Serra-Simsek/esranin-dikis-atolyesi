import type {
  CustomDesign,
  CustomOrderDetail,
  OptionGroup,
  Quote,
} from '@/shared/api/generated/model';
import { OPTION_GROUP_ORDER } from '../templates';

/** Tasarımın seçimleri GarmentPreview'un beklediği biçimde: grup → seçenek kodu. */
export function designSelections(design: CustomDesign): Partial<Record<OptionGroup, string>> {
  const selections: Partial<Record<OptionGroup, string>> = {};
  for (const option of design.selectedOptions) {
    selections[option.group] = option.code;
  }
  return selections;
}

/** Seçeneklerin adları, grup sırasıyla ("Yuvarlak yaka, Kısa kol, Midi"). */
export function designOptionNames(design: CustomDesign): string {
  return [...design.selectedOptions]
    .sort((a, b) => OPTION_GROUP_ORDER.indexOf(a.group) - OPTION_GROUP_ORDER.indexOf(b.group))
    .map((option) => option.name)
    .join(', ');
}

/** Son (geçerli) teklif; müşteri ve panel yalnızca bunu gösterir (G7 ortak kararları). */
export function latestQuote(order: Pick<CustomOrderDetail, 'quotes'>): Quote | undefined {
  return [...order.quotes].sort((a, b) => b.createdAt.localeCompare(a.createdAt))[0];
}

export function isQuoteExpired(quote: Quote, now: number = Date.now()): boolean {
  return new Date(quote.validUntil).getTime() <= now;
}
