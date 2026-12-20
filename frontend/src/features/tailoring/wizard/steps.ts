import { TEMPLATE_MEASUREMENTS } from '@/features/measurement';
import { TEMPLATE_OPTION_GROUPS } from '../templates';
import type { CustomDesignState } from './state';

export type WizardStepKey = 'model' | 'ozellestir' | 'kumas' | 'olcu' | 'ozet';

export type WizardStep = { key: WizardStepKey; number: number; label: string; path: string };

/** Beş adım (NFR-15; taslak 10a–10e). */
export const WIZARD_STEPS: WizardStep[] = [
  { key: 'model', number: 1, label: 'Model', path: '/ozel-dikim/model' },
  { key: 'ozellestir', number: 2, label: 'Özelleştir', path: '/ozel-dikim/ozellestir' },
  { key: 'kumas', number: 3, label: 'Kumaş', path: '/ozel-dikim/kumas' },
  { key: 'olcu', number: 4, label: 'Ölçü', path: '/ozel-dikim/olcu' },
  { key: 'ozet', number: 5, label: 'Özet', path: '/ozel-dikim/ozet' },
];

export const REQUEST_RECEIVED_PATH = '/ozel-dikim/talep-alindi';

export function stepPath(key: WizardStepKey): string {
  return WIZARD_STEPS.find((step) => step.key === key)!.path;
}

export function stepFromPath(pathname: string): WizardStep | undefined {
  const normalized = pathname.replace(/\/+$/, '');
  return WIZARD_STEPS.find((step) => step.path === normalized);
}

/** Adımın tamamlanıp tamamlanmadığı. Özet adımı talep gönderilince tamamlanır. */
export function isStepComplete(state: CustomDesignState, step: WizardStepKey): boolean {
  switch (step) {
    case 'model':
      return Boolean(state.templateId && state.templateCode);
    case 'ozellestir':
      return (
        state.templateCode !== null &&
        TEMPLATE_OPTION_GROUPS[state.templateCode].every((group) =>
          Boolean(state.selections[group]),
        )
      );
    case 'kumas':
      return Boolean(state.fabricId);
    case 'olcu': {
      if (!state.templateCode) return false;
      // Koşullu zorunlu ölçüler ve aralıklar ölçü adımında ve sunucuda denetlenir.
      return Object.entries(TEMPLATE_MEASUREMENTS[state.templateCode])
        .filter(([, rule]) => rule.required)
        .every(([code]) => state.measurements[code] !== undefined);
    }
    case 'ozet':
      return false;
  }
}

/**
 * Önceki adımlardan ilki eksikse onu döndürür; adres çubuğuyla ileri atlamayı engeller.
 * Bütün önceki adımlar tamamsa null döner.
 */
export function firstIncompleteStepBefore(
  state: CustomDesignState,
  step: WizardStepKey,
): WizardStep | null {
  for (const candidate of WIZARD_STEPS) {
    if (candidate.key === step) return null;
    if (!isStepComplete(state, candidate.key)) return candidate;
  }
  return null;
}

/** Adım göstergesinde bu adıma tıklanabilir mi (önceki adımların hepsi tamam). */
export function isStepReachable(state: CustomDesignState, step: WizardStepKey): boolean {
  return firstIncompleteStepBefore(state, step) === null;
}

export function nextStepPath(step: WizardStepKey): string {
  const index = WIZARD_STEPS.findIndex((candidate) => candidate.key === step);
  return WIZARD_STEPS[Math.min(index + 1, WIZARD_STEPS.length - 1)].path;
}

export function previousStepPath(step: WizardStepKey): string {
  const index = WIZARD_STEPS.findIndex((candidate) => candidate.key === step);
  return WIZARD_STEPS[Math.max(index - 1, 0)].path;
}
