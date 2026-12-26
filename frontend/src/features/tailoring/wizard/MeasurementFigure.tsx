import { useLayoutEffect, useRef } from 'react';
import { MEASUREMENTS, isMeasurementCode } from '@/features/measurement';
import { cn } from '@/shared/lib/utils';
import mannequinSvg from '../garments/mannequin.svg?raw';

// Ölçü çizgileri, g6-09'daki manken çiziminin (mannequin.svg) üstüne eklenen bir katmandır;
// iki SVG aynı viewBox'ı kullanır.
const VIEWBOX = '80 2 340 638';

type Line = { y: number; anchorX: number; front: string; back?: string };

const LINES: Record<string, Line> = {
  neck: { y: 47, anchorX: 214, front: 'M186 45 Q200 52 214 45', back: 'M186 45 Q200 40 214 45' },
  'shoulder-width': { y: 70, anchorX: 248, front: 'M152 70 Q200 80 248 70' },
  bust: {
    y: 121,
    anchorX: 254,
    front: 'M146 121 Q200 135 254 121',
    back: 'M146 121 Q200 110 254 121',
  },
  waist: {
    y: 190,
    anchorX: 240,
    front: 'M160 190 Q200 201 240 190',
    back: 'M160 190 Q200 182 240 190',
  },
  hip: {
    y: 262,
    anchorX: 254,
    front: 'M146 262 Q200 276 254 262',
    back: 'M146 262 Q200 251 254 262',
  },
  'arm-length': { y: 226, anchorX: 266, front: 'M256 72 L266 300 M251 72 H261 M261 300 H271' },
  'shirt-length': { y: 172, anchorX: 272, front: 'M272 60 V284 M266 60 H278 M266 284 H278' },
  'skirt-length': { y: 318, anchorX: 278, front: 'M278 190 V445 M272 190 H284 M272 445 H284' },
  'shoulder-to-ankle': {
    y: 400,
    anchorX: 284,
    front: 'M284 60 V584 M278 60 H290 M278 584 H290',
    back: 'M226 60 H278',
  },
};

export type MeasurementFigureProps = {
  codes: string[];
  active: string | null;
  values: Record<string, string>;
  invalid: string[];
  className?: string;
};

/** Ölçü adımında mankende odaktaki ölçünün yeri (taslak 10d). */
export function MeasurementFigure({
  codes,
  active,
  values,
  invalid,
  className,
}: MeasurementFigureProps) {
  const hostRef = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    const host = hostRef.current;
    if (!host) return;
    host.innerHTML = mannequinSvg;
    const svg = host.querySelector('svg');
    svg?.setAttribute('aria-hidden', 'true');
    svg?.setAttribute('focusable', 'false');
    svg?.setAttribute('class', 'size-full');
  }, []);

  return (
    <div className={cn('garment-preview relative aspect-[340/638]', className)}>
      <div ref={hostRef} className="absolute inset-0" />
      <svg
        viewBox={VIEWBOX}
        className="absolute inset-0 size-full overflow-visible"
        role="img"
        aria-label="Ölçülerin manken üzerindeki yerleri"
      >
        {codes.map((code) => {
          const line = LINES[code];
          if (!line) return null;
          const isActive = active === code;
          const isInvalid = invalid.includes(code);
          const value = values[code]?.trim();
          const name = isMeasurementCode(code) ? MEASUREMENTS[code].shortName : code;
          const stroke = isInvalid ? 'stroke-destructive' : 'stroke-primary';
          return (
            <g key={code}>
              <path
                d={line.front}
                fill="none"
                className={cn(stroke, isActive ? 'stroke-[4px]' : 'stroke-[1.6px]')}
                style={{ vectorEffect: 'non-scaling-stroke' }}
              />
              {line.back ? (
                <path
                  d={line.back}
                  fill="none"
                  strokeDasharray="4 4"
                  className={cn(stroke, 'stroke-[1.6px]')}
                  style={{ vectorEffect: 'non-scaling-stroke' }}
                />
              ) : null}
              <path
                d={`M${line.anchorX + 6} ${line.y} H318`}
                className="stroke-foreground"
                strokeDasharray="2 3"
                style={{ vectorEffect: 'non-scaling-stroke', strokeWidth: '0.8px' }}
              />
              <text
                x={322}
                y={line.y + 4}
                className={cn(
                  'text-[12px]',
                  isInvalid
                    ? 'fill-destructive font-bold'
                    : isActive
                      ? 'fill-primary font-bold'
                      : 'fill-foreground',
                )}
              >
                {value ? `${name} ${value} cm` : name}
              </text>
            </g>
          );
        })}
      </svg>
    </div>
  );
}
