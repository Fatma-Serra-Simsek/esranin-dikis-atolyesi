import { useGetFabric } from '@/shared/api/generated/catalog/catalog';

/** Taslaktaki kumaşın ilk görseli (desen giydirme için); kumaş yoksa undefined. */
export function useFabricImage(fabricId: string | null) {
  const fabric = useGetFabric(fabricId ?? '', { query: { enabled: Boolean(fabricId) } });
  const firstImage = fabric.data
    ? [...fabric.data.images].sort((a, b) => a.sortOrder - b.sortOrder)[0]
    : undefined;
  return { fabric, imageUrl: firstImage?.url };
}
