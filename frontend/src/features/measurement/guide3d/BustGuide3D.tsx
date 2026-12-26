import { Component, Suspense, lazy, useCallback, useId, useState, type ReactNode } from 'react';
import { cn } from '@/shared/lib/utils';

const BustGuideScene = lazy(() => import('./BustGuideScene'));

const INITIAL_ANGLE = -28;

const STEPS = [
  'Mezurayı göğsünüzün en geniş yerinden geçirin.',
  'Mezurayı yere paralel tutun, sıkmayın.',
  'Normal nefes alın ve değeri okuyun.',
] as const;

function isWebGLAvailable(): boolean {
  try {
    const context = document.createElement('canvas').getContext('webgl2');
    context?.getExtension('WEBGL_lose_context')?.loseContext();
    return context !== null;
  } catch {
    return false;
  }
}

/** 3D parçası ya da model yüklenemezse sayfa hata vermez; yerine yedek görünüm gösterilir. */
class SceneBoundary extends Component<
  { children: ReactNode; onError: () => void },
  { failed: boolean }
> {
  state = { failed: false };

  static getDerivedStateFromError() {
    return { failed: true };
  }

  componentDidCatch() {
    this.props.onError();
  }

  render() {
    return this.state.failed ? null : this.props.children;
  }
}

export type BustGuide3DProps = {
  /** Talimatın üstünde gösterilen başlık (ör. diyalog başlığı). */
  header?: ReactNode;
  /** Talimatın altında gösterilen içerik (ör. ölçü alanı). */
  children?: ReactNode;
  className?: string;
};

/**
 * Göğüs çevresi ölçü rehberi (g6-13; taslak 11): dönebilen manken ve üç adımlı talimat. 3D sahne
 * ayrı parça olarak geç yüklenir; yazılı talimat 3D olmadan da görünür.
 */
export function BustGuide3D({ header, children, className }: BustGuide3DProps) {
  const sliderId = useId();
  const [angle, setAngle] = useState(INITIAL_ANGLE);
  const [ready, setReady] = useState(false);
  const [available, setAvailable] = useState(isWebGLAvailable);
  const onReady = useCallback(() => setReady(true), []);

  return (
    <div className={cn('grid md:grid-cols-[minmax(0,48fr)_minmax(0,52fr)]', className)}>
      <div className="flex h-[20.625rem] flex-col items-center bg-secondary px-4 pt-2 pb-5 md:h-auto md:min-h-[32rem] md:pb-7">
        {available ? (
          <>
            {/* Yatay sürükleme mankeni çevirir, dikey sürükleme sayfayı kaydırır. */}
            <div
              role="img"
              aria-label="Göğüs çevresinde mezura olan manken"
              className="relative min-h-0 w-full flex-1 cursor-grab active:cursor-grabbing [&_*]:touch-pan-y!"
            >
              <div className="absolute inset-0">
                <SceneBoundary onError={() => setAvailable(false)}>
                  <Suspense fallback={null}>
                    <BustGuideScene angle={angle} onAngleChange={setAngle} onReady={onReady} />
                  </Suspense>
                </SceneBoundary>
              </div>
              {ready ? null : (
                <p
                  role="status"
                  className="absolute inset-0 grid place-items-center text-sm text-secondary-foreground"
                >
                  Model yükleniyor
                </p>
              )}
            </div>
            <label htmlFor={sliderId} className="pt-1 text-sm text-foreground">
              Mankeni çevirin
            </label>
            <input
              id={sliderId}
              type="range"
              min={-180}
              max={180}
              value={angle}
              disabled={!ready}
              aria-valuetext={`${angle} derece`}
              onChange={(event) => setAngle(event.target.valueAsNumber)}
              className="mt-2 h-5 w-64 max-w-full cursor-pointer accent-primary"
            />
          </>
        ) : (
          <p
            role="status"
            className="m-auto max-w-64 text-center text-sm text-secondary-foreground"
          >
            3D manken bu cihazda gösterilemiyor. Ölçünüzü yazılı adımları izleyerek alabilirsiniz.
          </p>
        )}
      </div>

      <div className="flex min-w-0 flex-col gap-6 p-4 pt-5 md:p-10 md:pt-8">
        {header}
        <ol className="list-decimal space-y-3 pl-6 text-base text-foreground marker:font-bold marker:text-primary">
          {STEPS.map((step) => (
            <li key={step}>{step}</li>
          ))}
        </ol>
        {children}
      </div>
    </div>
  );
}
