import { MEASUREMENTS, MEASUREMENT_CODES, MeasurementGuide3D } from '@/features/measurement';

/**
 * Geliştirme sayfası (g6-13): 3D ölçü rehberini her ölçü için tek başına gösterir. Yalnızca
 * import.meta.env.DEV iken rotaya eklenir. Tek ölçü için ?olcu=<kod> kullanılır.
 */
export function MeasurementGuideDevPage() {
  const only = new URLSearchParams(window.location.search).get('olcu');
  const codes = MEASUREMENT_CODES.filter((code) => !only || code === only);

  return (
    <div className="space-y-6">
      <h1 className="font-heading text-3xl font-semibold">3D ölçü rehberi</h1>
      {codes.map((code) => (
        <MeasurementGuide3D
          key={code}
          code={code}
          header={
            <h2 className="font-heading text-2xl font-semibold">{MEASUREMENTS[code].name}</h2>
          }
          className="overflow-hidden rounded-2xl border border-border bg-card"
        />
      ))}
    </div>
  );
}
