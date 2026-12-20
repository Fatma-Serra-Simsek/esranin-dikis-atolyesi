import { useId, useLayoutEffect, useMemo, useRef, type CSSProperties } from 'react';
import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';
import { assetUrl } from '@/shared/lib/asset-url';
import { cn } from '@/shared/lib/utils';
import { OPTION_GROUP_ORDER } from '../templates';
import dressSvg from './dress.svg?raw';
import { GARMENT_CROPS, GARMENT_VIEWBOX, OPTION_NAMES, TEMPLATE_NAMES } from './labels';
import shirtSvg from './shirt.svg?raw';
import skirtSvg from './skirt.svg?raw';

// Kendi statik dosyalarımızdır; kullanıcıdan gelen hiçbir metin bu yolla yerleştirilmez.
const SOURCES: Record<TemplateCode, string> = {
  SKIRT: skirtSvg,
  DRESS: dressSvg,
  SHIRT: shirtSvg,
};

export type GarmentPreviewProps = {
  templateCode: TemplateCode;
  /** Grup → seçenek kodu. Seçimi olmayan grupta ilk seçenek çizilir. */
  selections: Partial<Record<OptionGroup, string>>;
  /** Kumaşın görseli; verilirse kumaş alanları bu görselle desenlenir, yoksa düz gri. */
  fabricImageUrl?: string | null;
  /** Bir grup adı: çizimin yalnızca o bölgesi gösterilir (seçenek küçük resimleri). */
  crop?: OptionGroup;
  className?: string;
  /** Erişilebilir ad; verilmezse seçimlerden üretilir (ör. "Elbise: V yaka, uzun kol, midi"). */
  title?: string;
};

function cropBox(code: TemplateCode, group: OptionGroup, option: string | undefined): string {
  const crop = GARMENT_CROPS[code][group];
  if (!crop) return GARMENT_VIEWBOX;
  if (typeof crop === 'string') return crop;
  return (option && crop[option]) ?? Object.values(crop)[0] ?? GARMENT_VIEWBOX;
}

/**
 * Tasarımın 2D çizimi (g6-09; ADR-008). SVG bir kez yerleştirilir; seçim değişince yalnızca
 * katmanların hidden özniteliği değişir (NFR-03).
 */
// Kumaş karosunun çizimdeki boyu (kıyafet yaklaşık 230 birim genişliğinde).
const FABRIC_TILE = 100;

// Örnek kumaşlar için public/images/kumas-dokulari altında, fotoğraftan üretilmiş
// ışığı düzleştirilmiş dikişsiz dokular var. Listede olmayan kumaşta fotoğrafın ortası kullanılır.
const FABRIC_SWATCHES = new Set([
  'acik-mavi-ince-denim-1',
  'antrasit-gri-yunlu-kase-1',
  'beyaz-pamuklu-poplin-1',
  'bordo-krep-1',
  'desenli-yazlik-viskon-1',
  'dogal-bej-keten-1',
  'ekru-ham-keten-1',
  'gri-suprem-penye-1',
  'hardal-sari-viskon-1',
  'kahverengi-fitilli-kadife-1',
  'kamel-bej-yunlu-kumas-1',
  'kirmizi-saten-1',
  'koyu-lacivert-denim-1',
  'lacivert-ince-sifon-1',
  'mavi-cizgili-pamuklu-1',
  'murdum-mor-kadife-1',
  'pudra-pembe-sifon-1',
  'siyah-dokumlu-krep-1',
  'siyah-esnek-penye-1',
  'zumrut-yesil-saten-1',
]);

function swatchFor(fabricImageUrl: string | null | undefined): string {
  const match = fabricImageUrl?.match(/\/uploads\/fabrics\/([^/?]+)\.webp$/);
  return match && FABRIC_SWATCHES.has(match[1]) ? `/images/kumas-dokulari/${match[1]}.webp` : '';
}

export function GarmentPreview({
  templateCode,
  selections,
  fabricImageUrl,
  crop,
  className,
  title,
}: GarmentPreviewProps) {
  const hostRef = useRef<HTMLDivElement>(null);
  const defaultsRef = useRef<Partial<Record<string, string>>>({});
  const patternId = `garment-fabric-${useId().replace(/[^a-zA-Z0-9_-]/g, '')}`;
  const selectionKey = OPTION_GROUP_ORDER.map((group) => selections[group] ?? '').join('|');

  useLayoutEffect(() => {
    const host = hostRef.current;
    if (!host) return;
    host.innerHTML = SOURCES[templateCode];
    const svg = host.querySelector('svg');
    if (!svg) return;
    svg.setAttribute('aria-hidden', 'true');
    svg.setAttribute('focusable', 'false');
    svg.setAttribute('preserveAspectRatio', 'xMidYMid meet');
    svg.setAttribute('class', 'size-full');
    // Her grubun varsayılanı dosyadaki ilk seçenektir.
    const defaults: Partial<Record<string, string>> = {};
    svg.querySelectorAll<SVGGElement>('[data-group]').forEach((layer) => {
      const group = layer.dataset.group!;
      defaults[group] ??= layer.dataset.option;
    });
    defaultsRef.current = defaults;
  }, [templateCode]);

  useLayoutEffect(() => {
    const svg = hostRef.current?.querySelector('svg');
    if (!svg) return;
    const chosen: Partial<Record<string, string>> = { ...defaultsRef.current };
    selectionKey.split('|').forEach((code, index) => {
      if (code) chosen[OPTION_GROUP_ORDER[index]] = code;
    });
    svg.querySelectorAll<SVGGElement>('[data-group]').forEach((layer) => {
      layer.toggleAttribute('hidden', chosen[layer.dataset.group!] !== layer.dataset.option);
    });
    const groupCode = crop ? chosen[crop] : undefined;
    svg.setAttribute('viewBox', crop ? cropBox(templateCode, crop, groupCode) : GARMENT_VIEWBOX);
  }, [templateCode, selectionKey, crop]);

  const label = useMemo(() => {
    if (title) return title;
    const parts = OPTION_GROUP_ORDER.map((group) => selections[group])
      .filter((code): code is string => Boolean(code))
      .map((code) => (OPTION_NAMES[code] ?? code).toLocaleLowerCase('tr'));
    return parts.length > 0
      ? `${TEMPLATE_NAMES[templateCode]}: ${parts.join(', ')}`
      : TEMPLATE_NAMES[templateCode];
  }, [selections, templateCode, title]);

  const imageUrl = fabricImageUrl ? assetUrl(fabricImageUrl) : '';
  const swatchUrl = swatchFor(fabricImageUrl);
  const style = imageUrl
    ? ({ '--garment-fabric': `url(#${patternId})` } as CSSProperties)
    : undefined;

  return (
    <div
      role="img"
      aria-label={label}
      className={cn('garment-preview relative', !crop && 'aspect-[440/638]', className)}
      style={style}
    >
      {imageUrl ? (
        <svg width="0" height="0" className="absolute" aria-hidden="true" focusable="false">
          <defs>
            {/* Kumaş, gerçek ölçeğe yakın küçük ve dikişsiz bir doku karosu olarak döşenir;
                böylece desen ve renk manken üzerinde bütün olarak görünür. */}
            <pattern
              id={patternId}
              patternUnits="userSpaceOnUse"
              width={FABRIC_TILE}
              height={FABRIC_TILE}
            >
              {swatchUrl ? (
                <image href={swatchUrl} width={FABRIC_TILE} height={FABRIC_TILE} />
              ) : (
                <svg width={FABRIC_TILE} height={FABRIC_TILE} viewBox="300 300 400 400">
                  <image
                    href={imageUrl}
                    width="1000"
                    height="1000"
                    preserveAspectRatio="xMidYMid slice"
                  />
                </svg>
              )}
            </pattern>
          </defs>
        </svg>
      ) : null}
      <div ref={hostRef} className="size-full" />
      {crop ? null : (
        <span
          aria-hidden="true"
          className="absolute text-[0.65rem] font-medium text-foreground sm:text-xs"
          style={{ left: '83%', top: '41%', transform: 'translateX(-50%)' }}
        >
          Arka
        </span>
      )}
    </div>
  );
}
