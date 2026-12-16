import { useCallback, useMemo } from 'react';
import { useSearchParams } from 'react-router';

type FilterValues = Record<string, string | number | undefined>;

export function useUrlFilters<T extends FilterValues>(defaults: T) {
  const [searchParams, setSearchParams] = useSearchParams();

  const filters = useMemo(() => {
    const result = { ...defaults } as Record<string, string | number | undefined>;

    for (const key of Object.keys(defaults)) {
      const raw = searchParams.get(key);
      if (raw === null || raw === '') {
        result[key] = defaults[key];
      } else if (typeof defaults[key] === 'number') {
        const parsed = Number(raw);
        result[key] = Number.isFinite(parsed) && parsed >= 0 ? parsed : defaults[key];
      } else {
        result[key] = raw;
      }
    }

    const pageRaw = searchParams.get('page');
    if (pageRaw !== null) {
      const parsedPage = Number(pageRaw);
      result.page = Number.isInteger(parsedPage) && parsedPage >= 1 ? parsedPage : 1;
    } else if (!('page' in result)) {
      result.page = 1;
    }

    return result as T & { page: number };
  }, [defaults, searchParams]);

  const setFilters = useCallback(
    (patch: Partial<T & { page: number }>) => {
      const next = new URLSearchParams(searchParams);
      const isOnlyPageChange = Object.keys(patch).length === 1 && 'page' in patch;

      for (const [key, value] of Object.entries(patch)) {
        if (value === undefined || value === '' || value === null) {
          next.delete(key);
        } else {
          next.set(key, String(value));
        }
      }

      if (!isOnlyPageChange && !('page' in patch)) {
        next.set('page', '1');
      }

      if (next.get('page') === '1') {
        next.delete('page');
      }

      setSearchParams(next);
    },
    [searchParams, setSearchParams],
  );

  const resetFilters = useCallback(() => {
    setSearchParams(new URLSearchParams());
  }, [setSearchParams]);

  return { filters, setFilters, resetFilters };
}
