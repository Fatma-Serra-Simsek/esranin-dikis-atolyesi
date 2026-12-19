import { initialCustomDesignState, type CustomDesignState } from './state';

/** Taslak, sekme kapanana kadar sessionStorage'da tutulur (sunucuda taslak v1.0'da; FR-4.7). */
export const DRAFT_STORAGE_KEY = 'esra.customDesign.draft';

export function loadDraft(): CustomDesignState {
  try {
    const raw = window.sessionStorage.getItem(DRAFT_STORAGE_KEY);
    if (!raw) return initialCustomDesignState;
    const parsed = JSON.parse(raw) as Partial<CustomDesignState>;
    return { ...initialCustomDesignState, ...parsed };
  } catch {
    return initialCustomDesignState;
  }
}

export function saveDraft(state: CustomDesignState): void {
  try {
    window.sessionStorage.setItem(DRAFT_STORAGE_KEY, JSON.stringify(state));
  } catch {
    // sessionStorage erişilemezse taslak yalnızca bellekte kalır.
  }
}

/** Teklif talebi gönderilince çağrılır (g6-15). */
export function clearDraft(): void {
  try {
    window.sessionStorage.removeItem(DRAFT_STORAGE_KEY);
  } catch {
    // Silinemezse bir sonraki taslak üzerine yazar.
  }
}
