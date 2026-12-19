import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';
import {
  GARMENT_OPTION_CODES,
  GarmentPreview,
  OPTION_GROUP_ORDER,
  OPTION_NAMES,
  TEMPLATE_NAMES,
} from '@/features/tailoring';

type Combination = Partial<Record<OptionGroup, string>>;

function combinations(code: TemplateCode): Combination[] {
  let result: Combination[] = [{}];
  for (const group of OPTION_GROUP_ORDER) {
    const options = GARMENT_OPTION_CODES[code][group];
    if (!options) continue;
    result = result.flatMap((combo) => options.map((option) => ({ ...combo, [group]: option })));
  }
  return result;
}

const TEMPLATES: TemplateCode[] = ['DRESS', 'SKIRT', 'SHIRT'];

/**
 * Geliştirme sayfası (g6-09): üç modelin bütün seçenek kombinasyonları. Yalnızca
 * import.meta.env.DEV iken rotaya eklenir; çizimlerin kontrolü içindir.
 */
export function GarmentGalleryPage() {
  return (
    <div className="space-y-10">
      <h1 className="text-2xl font-semibold">Kalıplar (geliştirme)</h1>
      {TEMPLATES.map((code) => {
        const combos = combinations(code);
        return (
          <section key={code} className="space-y-4">
            <h2 className="text-xl font-semibold">
              {TEMPLATE_NAMES[code]} ({combos.length} kombinasyon)
            </h2>
            <ul className="grid grid-cols-2 gap-3 sm:grid-cols-4 lg:grid-cols-6">
              {combos.map((combo) => {
                const key = OPTION_GROUP_ORDER.map((group) => combo[group] ?? '-').join('/');
                return (
                  <li key={key} className="rounded-lg border border-border bg-secondary p-2">
                    <GarmentPreview templateCode={code} selections={combo} className="w-full" />
                    <p className="mt-1 text-[0.7rem] leading-tight text-muted-foreground">
                      {OPTION_GROUP_ORDER.map((group) => combo[group])
                        .filter(Boolean)
                        .map((option) => OPTION_NAMES[option!])
                        .join(', ')}
                    </p>
                  </li>
                );
              })}
            </ul>
          </section>
        );
      })}
    </div>
  );
}
