import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';

/** Sihirbazın bütün durumu tek reducer'dadır (g6-07). */
export type CustomDesignState = {
  templateId: string | null;
  templateCode: TemplateCode | null;
  /** Grup → seçilen seçeneğin kimliği. */
  selections: Partial<Record<OptionGroup, string>>;
  fabricId: string | null;
  /** Ölçü kodu → cm. */
  measurements: Record<string, number>;
  saveToProfile: boolean;
  addressId: string | null;
  /** Teklif talebinde sunucunun döndürdüğü alan hataları (ör. measurements.waist). */
  serverErrors: Record<string, string[]>;
};

export const initialCustomDesignState: CustomDesignState = {
  templateId: null,
  templateCode: null,
  selections: {},
  fabricId: null,
  measurements: {},
  saveToProfile: true,
  addressId: null,
  serverErrors: {},
};

export type CustomDesignAction =
  | { type: 'selectTemplate'; templateId: string; templateCode: TemplateCode }
  | { type: 'selectOption'; group: OptionGroup; optionId: string }
  | { type: 'setDefaultOptions'; selections: Partial<Record<OptionGroup, string>> }
  | { type: 'selectFabric'; fabricId: string | null }
  | { type: 'setMeasurements'; measurements: Record<string, number> }
  | { type: 'setSaveToProfile'; saveToProfile: boolean }
  | { type: 'selectAddress'; addressId: string | null }
  | { type: 'setServerErrors'; errors: Record<string, string[]> }
  | { type: 'reset' };

function withoutErrors(errors: Record<string, string[]>, prefix: string): Record<string, string[]> {
  return Object.fromEntries(Object.entries(errors).filter(([key]) => !key.startsWith(prefix)));
}

export function customDesignReducer(
  state: CustomDesignState,
  action: CustomDesignAction,
): CustomDesignState {
  switch (action.type) {
    case 'selectTemplate':
      if (state.templateId === action.templateId) return state;
      // Şablon değişince seçimler sıfırlanır, ölçüler korunur.
      return {
        ...state,
        templateId: action.templateId,
        templateCode: action.templateCode,
        selections: {},
        serverErrors: {},
      };
    case 'selectOption':
      return {
        ...state,
        selections: { ...state.selections, [action.group]: action.optionId },
        serverErrors: withoutErrors(state.serverErrors, 'optionIds'),
      };
    case 'setDefaultOptions':
      // Yalnızca seçimi olmayan grupları doldurur.
      return { ...state, selections: { ...action.selections, ...state.selections } };
    case 'selectFabric':
      return {
        ...state,
        fabricId: action.fabricId,
        serverErrors: withoutErrors(state.serverErrors, 'fabricId'),
      };
    case 'setMeasurements':
      return {
        ...state,
        measurements: action.measurements,
        serverErrors: withoutErrors(state.serverErrors, 'measurements.'),
      };
    case 'setSaveToProfile':
      return { ...state, saveToProfile: action.saveToProfile };
    case 'selectAddress':
      return { ...state, addressId: action.addressId };
    case 'setServerErrors':
      return { ...state, serverErrors: action.errors };
    case 'reset':
      return initialCustomDesignState;
    default:
      return state;
  }
}
