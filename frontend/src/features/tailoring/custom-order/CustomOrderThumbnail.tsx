import { Scissors } from 'lucide-react';
import { useGetCustomOrder } from '@/shared/api/generated/tailoring/tailoring';
import { cn } from '@/shared/lib/utils';
import { GarmentPreview } from '../garments/GarmentPreview';
import { useFabricImage } from '../wizard/useFabricImage';
import { designSelections } from './design';

export type CustomOrderThumbnailProps = {
  customOrderId: string;
  className?: string;
};

/**
 * Sepetteki özel dikim satırının küçük görseli (g7-10). Sepet satırında görsel yoktur; tasarım
 * müşterinin özel siparişinden okunur ve GarmentPreview ile çizilir.
 */
export function CustomOrderThumbnail({ customOrderId, className }: CustomOrderThumbnailProps) {
  const order = useGetCustomOrder(customOrderId, { query: { staleTime: 5 * 60 * 1000 } });
  const design = order.data?.design;
  const { imageUrl } = useFabricImage(design?.fabric.id ?? null);

  return (
    <div
      className={cn(
        'flex items-center justify-center overflow-hidden bg-[color-mix(in_oklab,var(--secondary)_70%,var(--background))]',
        className,
      )}
    >
      {design ? (
        <GarmentPreview
          templateCode={design.template.code}
          selections={designSelections(design)}
          fabricImageUrl={imageUrl}
          className="size-full p-1"
        />
      ) : (
        <Scissors className="size-5 text-muted-foreground" aria-hidden="true" />
      )}
    </div>
  );
}
