import type { CustomDesign } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { GarmentPreview } from '../garments/GarmentPreview';
import { useFabricImage } from '../wizard/useFabricImage';
import { designSelections } from './design';

export type CustomOrderPreviewProps = {
  design: CustomDesign;
  className?: string;
};

/** Özel siparişin 2D görseli, seçili kumaşla (17b, 08b). */
export function CustomOrderPreview({ design, className }: CustomOrderPreviewProps) {
  const { imageUrl } = useFabricImage(design.fabric.id);
  return (
    <div
      className={cn(
        'flex items-center justify-center rounded-2xl bg-[color-mix(in_oklab,var(--secondary)_70%,var(--background))] p-4',
        className,
      )}
    >
      <GarmentPreview
        templateCode={design.template.code}
        selections={designSelections(design)}
        fabricImageUrl={imageUrl}
        className="h-full max-h-full max-w-full"
      />
    </div>
  );
}
