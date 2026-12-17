import type { QueryClient } from '@tanstack/react-query';
import {
  getListCategoriesQueryKey,
  getListFabricsQueryKey,
  getListProductsQueryKey,
  getListWorkshopFabricsQueryKey,
  getListWorkshopProductsQueryKey,
} from '@/shared/api/generated/catalog/catalog';

export async function invalidateCatalogQueries(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: getListWorkshopProductsQueryKey() }),
    queryClient.invalidateQueries({ queryKey: getListWorkshopFabricsQueryKey() }),
    queryClient.invalidateQueries({ queryKey: getListProductsQueryKey() }),
    queryClient.invalidateQueries({ queryKey: getListFabricsQueryKey() }),
    queryClient.invalidateQueries({ queryKey: getListCategoriesQueryKey() }),
    queryClient.invalidateQueries({
      predicate: (query) => {
        const head = query.queryKey[0];
        return (
          typeof head === 'string' &&
          (head.startsWith('/api/products/') || head.startsWith('/api/fabrics/'))
        );
      },
    }),
  ]);
}
