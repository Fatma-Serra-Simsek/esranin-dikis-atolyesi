import { useEffect, useMemo, useReducer, type ReactNode } from 'react';
import { CustomDesignContext } from './CustomDesignContext';
import { loadDraft, saveDraft } from './draft';
import { customDesignReducer } from './state';

/** Sihirbazın durumunu tutar ve her değişiklikte taslağa yazar. */
export function CustomDesignProvider({ children }: { children: ReactNode }) {
  const [state, dispatch] = useReducer(customDesignReducer, undefined, loadDraft);

  useEffect(() => {
    saveDraft(state);
  }, [state]);

  const value = useMemo(() => ({ state, dispatch }), [state]);
  return <CustomDesignContext.Provider value={value}>{children}</CustomDesignContext.Provider>;
}
