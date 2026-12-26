import { BustGuide3D } from '@/features/measurement';

/**
 * Geliştirme sayfası (g6-13): 3D ölçü kesitini tek başına gösterir. Yalnızca
 * import.meta.env.DEV iken rotaya eklenir.
 */
export function BustGuideDevPage() {
  return (
    <div className="space-y-6">
      <h1 className="font-heading text-3xl font-semibold">3D ölçü kesiti: göğüs çevresi</h1>
      <BustGuide3D className="overflow-hidden rounded-2xl border border-border bg-card" />
    </div>
  );
}
