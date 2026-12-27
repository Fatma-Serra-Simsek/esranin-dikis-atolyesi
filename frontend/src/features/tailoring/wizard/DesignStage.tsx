import type { ReactNode } from 'react';
import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';
import { GarmentPreview } from '../garments/GarmentPreview';

type DesignStageProps = {
  templateCode: TemplateCode;
  selections: Partial<Record<OptionGroup, string>>;
  fabricImageUrl?: string | null;
  note?: ReactNode;
};

/**
 * Adımların solundaki 2D görsel alanı (masaüstünde genişliğin %56'sı). Mobilde adım göstergesinin
 * altında 256 px yüksekliğindedir ve kaydırınca üstte sabit kalır (g5-18 tasarım kararı 3). Zemin,
 * altından kayan içerik görünmesin diye saydam değildir.
 */
export function DesignStage({ templateCode, selections, fabricImageUrl, note }: DesignStageProps) {
  return (
    <div className="sticky top-14 z-20 -mx-4 h-64 bg-[color-mix(in_oklab,var(--secondary)_40%,var(--background))] px-4 sm:-mx-6 sm:px-6 md:top-24 md:mx-0 md:h-[calc(100svh-8rem)] md:max-h-[50rem] md:min-h-[32rem] md:rounded-2xl md:px-6">
      <div className="relative flex size-full items-center justify-center py-2">
        <GarmentPreview
          templateCode={templateCode}
          selections={selections}
          fabricImageUrl={fabricImageUrl}
          className="h-full max-w-full"
        />
        {note ? (
          <p className="absolute top-3 left-0 max-w-[7.5rem] text-xs text-foreground md:top-6 md:max-w-40 md:text-sm">
            {note}
          </p>
        ) : null}
      </div>
    </div>
  );
}
