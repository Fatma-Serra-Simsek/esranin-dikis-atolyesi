import { StretchLevel, ThicknessLevel } from '@/shared/api/generated/model';

export const STRETCH_LEVEL_LABELS: Record<StretchLevel, string> = {
  [StretchLevel.None]: 'Yok',
  [StretchLevel.Low]: 'Düşük',
  [StretchLevel.Medium]: 'Orta',
  [StretchLevel.High]: 'Yüksek',
};

export const THICKNESS_LEVEL_LABELS: Record<ThicknessLevel, string> = {
  [ThicknessLevel.Thin]: 'İnce',
  [ThicknessLevel.Medium]: 'Orta',
  [ThicknessLevel.Thick]: 'Kalın',
};
