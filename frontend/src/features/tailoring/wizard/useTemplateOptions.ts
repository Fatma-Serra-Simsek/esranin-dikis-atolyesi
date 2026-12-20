import { useMemo } from 'react';
import type { OptionGroup, TemplateOption } from '@/shared/api/generated/model';
import { useGetDesignTemplateOptions } from '@/shared/api/generated/tailoring/tailoring';
import type { CustomDesignState } from './state';

/** Seçili şablonun seçenekleri ve taslaktaki seçimlerin kodları (GarmentPreview için). */
export function useTemplateOptions(state: CustomDesignState) {
  const query = useGetDesignTemplateOptions(state.templateId ?? '', {
    query: { enabled: Boolean(state.templateId), staleTime: Infinity },
  });

  const selectionCodes = useMemo(() => {
    const codes: Partial<Record<OptionGroup, string>> = {};
    for (const group of query.data?.optionGroups ?? []) {
      const id = state.selections[group.group];
      const option = group.options.find((candidate: TemplateOption) => candidate.id === id);
      if (option) codes[group.group] = option.code;
    }
    return codes;
  }, [query.data, state.selections]);

  return { ...query, selectionCodes };
}
