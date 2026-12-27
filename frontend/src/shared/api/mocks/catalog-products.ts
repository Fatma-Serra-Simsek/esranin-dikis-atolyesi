import { http, HttpResponse } from 'msw';
import type { Category, ProductDetail, ProductPage, ProductSummary } from '../generated/model';

const mockCategories: Category[] = [
  { id: 'cat-elbise', name: 'Elbise', slug: 'elbise', sortOrder: 1, isActive: true },
  { id: 'cat-etek', name: 'Etek', slug: 'etek', sortOrder: 2, isActive: true },
  { id: 'cat-gomlek', name: 'Gömlek', slug: 'gomlek', sortOrder: 3, isActive: true },
  { id: 'cat-bluz', name: 'Bluz', slug: 'bluz', sortOrder: 4, isActive: true },
];

const mockProducts: ProductDetail[] = [
  {
    id: 'prod-01',
    categoryId: 'cat-elbise',
    name: 'Keten Yazlık Elbise',
    slug: 'keten-yazlik-elbise',
    description:
      'Doğal dokulu %100 keten kumaştan dikilmiş, nefes alan, günlük ve özel gün kullanımına uygun yazlık elbise.',
    price: 1249.9,
    garmentTemplateId: '7e3a1c10-5d2b-4f6a-9c01-000000000002',
    variants: [
      { id: 'v-01-xs', size: 'XS', stockQuantity: 2 },
      { id: 'v-01-s', size: 'S', stockQuantity: 5 },
      { id: 'v-01-m', size: 'M', stockQuantity: 4 },
      { id: 'v-01-l', size: 'L', stockQuantity: 0 },
      { id: 'v-01-xl', size: 'XL', stockQuantity: 1 },
    ],
    images: [],
    createdAt: '2026-12-12T10:00:00Z',
  },
  {
    id: 'prod-02',
    categoryId: 'cat-etek',
    name: 'Pileli Midi Etek',
    slug: 'pileli-midi-etek',
    description: 'Yüksek bel kesimli, ince krep kumaştan hazırlanmış akışkan pileli midi etek.',
    price: 849.9,
    garmentTemplateId: '7e3a1c10-5d2b-4f6a-9c01-000000000001',
    variants: [
      { id: 'v-02-xs', size: 'XS', stockQuantity: 3 },
      { id: 'v-02-s', size: 'S', stockQuantity: 6 },
      { id: 'v-02-m', size: 'M', stockQuantity: 3 },
      { id: 'v-02-l', size: 'L', stockQuantity: 2 },
      { id: 'v-02-xl', size: 'XL', stockQuantity: 0 },
    ],
    images: [],
    createdAt: '2026-12-11T10:00:00Z',
  },
  {
    id: 'prod-03',
    categoryId: 'cat-gomlek',
    name: 'Poplin Gömlek',
    slug: 'poplin-gomlek',
    description: 'Sık dokunmuş pamuklu poplin kumaştan klasik yakalı, rahat kalıp gömlek.',
    price: 699.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-03-xs', size: 'XS', stockQuantity: 4 },
      { id: 'v-03-s', size: 'S', stockQuantity: 7 },
      { id: 'v-03-m', size: 'M', stockQuantity: 5 },
      { id: 'v-03-l', size: 'L', stockQuantity: 3 },
      { id: 'v-03-xl', size: 'XL', stockQuantity: 2 },
    ],
    images: [],
    createdAt: '2026-12-10T10:00:00Z',
  },
  {
    id: 'prod-04',
    categoryId: 'cat-elbise',
    name: 'Krep Elbise',
    slug: 'krep-elbise',
    description: 'Dökümlü krep kumaştan uzun kollu, bele oturan zarif kesimli elbise.',
    price: 1399.9,
    garmentTemplateId: '7e3a1c10-5d2b-4f6a-9c01-000000000002',
    variants: [
      { id: 'v-04-xs', size: 'XS', stockQuantity: 1 },
      { id: 'v-04-s', size: 'S', stockQuantity: 3 },
      { id: 'v-04-m', size: 'M', stockQuantity: 2 },
      { id: 'v-04-l', size: 'L', stockQuantity: 4 },
      { id: 'v-04-xl', size: 'XL', stockQuantity: 1 },
    ],
    images: [],
    createdAt: '2026-12-09T10:00:00Z',
  },
  {
    id: 'prod-05',
    categoryId: 'cat-etek',
    name: 'Kalem Etek',
    slug: 'kalem-etek',
    description: 'Likralı gabardin kumaştan astarlı, arka yırtmaç detaylı klasik kalem etek.',
    price: 779.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-05-xs', size: 'XS', stockQuantity: 0 },
      { id: 'v-05-s', size: 'S', stockQuantity: 4 },
      { id: 'v-05-m', size: 'M', stockQuantity: 6 },
      { id: 'v-05-l', size: 'L', stockQuantity: 2 },
      { id: 'v-05-xl', size: 'XL', stockQuantity: 0 },
    ],
    images: [],
    createdAt: '2026-12-08T10:00:00Z',
  },
  {
    id: 'prod-06',
    categoryId: 'cat-gomlek',
    name: 'Keten Gömlek',
    slug: 'keten-gomlek',
    description: 'Yıkanmış yumuşak keten kumaştan sedef düğmeli, mevsimlik rahat gömlek.',
    price: 749.9,
    garmentTemplateId: '7e3a1c10-5d2b-4f6a-9c01-000000000003',
    variants: [
      { id: 'v-06-xs', size: 'XS', stockQuantity: 2 },
      { id: 'v-06-s', size: 'S', stockQuantity: 0 },
      { id: 'v-06-m', size: 'M', stockQuantity: 3 },
      { id: 'v-06-l', size: 'L', stockQuantity: 2 },
      { id: 'v-06-xl', size: 'XL', stockQuantity: 1 },
    ],
    images: [],
    createdAt: '2026-12-07T10:00:00Z',
  },
  {
    id: 'prod-07',
    categoryId: 'cat-elbise',
    name: 'Çiçekli Elbise',
    slug: 'cicekli-elbise',
    description: 'Viskon dokuma kumaştan büzgülü bel detaylı, hafif ve ferah çiçek desenli elbise.',
    price: 1149.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-07-xs', size: 'XS', stockQuantity: 0 },
      { id: 'v-07-s', size: 'S', stockQuantity: 0 },
      { id: 'v-07-m', size: 'M', stockQuantity: 0 },
      { id: 'v-07-l', size: 'L', stockQuantity: 0 },
      { id: 'v-07-xl', size: 'XL', stockQuantity: 0 },
    ],
    images: [],
    createdAt: '2026-12-06T10:00:00Z',
  },
  {
    id: 'prod-08',
    categoryId: 'cat-etek',
    name: 'Kloş Etek',
    slug: 'klos-etek',
    description: 'Pamuklu poplin kumaştan gizli cepli ve fermuarlı, A kesim kloş etek.',
    price: 799.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-08-xs', size: 'XS', stockQuantity: 3 },
      { id: 'v-08-s', size: 'S', stockQuantity: 4 },
      { id: 'v-08-m', size: 'M', stockQuantity: 2 },
      { id: 'v-08-l', size: 'L', stockQuantity: 1 },
      { id: 'v-08-xl', size: 'XL', stockQuantity: 2 },
    ],
    images: [],
    createdAt: '2026-12-05T10:00:00Z',
  },
  {
    id: 'prod-09',
    categoryId: 'cat-bluz',
    name: 'Kruvaze Keten Bluz',
    slug: 'kruvaze-keten-bluz',
    description: 'Doğal keten kumaştan kuşak detaylı, V yaka kruvaze kesim bluz.',
    price: 649.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-09-xs', size: 'XS', stockQuantity: 2 },
      { id: 'v-09-s', size: 'S', stockQuantity: 3 },
      { id: 'v-09-m', size: 'M', stockQuantity: 4 },
      { id: 'v-09-l', size: 'L', stockQuantity: 0 },
      { id: 'v-09-xl', size: 'XL', stockQuantity: 1 },
    ],
    images: [],
    createdAt: '2026-12-04T10:00:00Z',
  },
  {
    id: 'prod-10',
    categoryId: 'cat-elbise',
    name: 'Saten Davet Elbisesi',
    slug: 'saten-davet-elbisesi',
    description: 'İpeksi dokulu mat saten kumaştan verev kesimli, zarif akşam elbisesi.',
    price: 1899.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-10-xs', size: 'XS', stockQuantity: 1 },
      { id: 'v-10-s', size: 'S', stockQuantity: 2 },
      { id: 'v-10-m', size: 'M', stockQuantity: 2 },
      { id: 'v-10-l', size: 'L', stockQuantity: 1 },
      { id: 'v-10-xl', size: 'XL', stockQuantity: 0 },
    ],
    images: [],
    createdAt: '2026-12-03T10:00:00Z',
  },
  {
    id: 'prod-11',
    categoryId: 'cat-bluz',
    name: 'Fırfır Yakalı Viskon Bluz',
    slug: 'firfir-yakali-viskon-bluz',
    description: 'Hafif viskon kumaştan dikilmiş, manşetleri lastikli günlük bluz.',
    price: 549.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-11-xs', size: 'XS', stockQuantity: 0 },
      { id: 'v-11-s', size: 'S', stockQuantity: 0 },
      { id: 'v-11-m', size: 'M', stockQuantity: 0 },
      { id: 'v-11-l', size: 'L', stockQuantity: 0 },
      { id: 'v-11-xl', size: 'XL', stockQuantity: 0 },
    ],
    images: [],
    createdAt: '2026-12-02T10:00:00Z',
  },
  {
    id: 'prod-12',
    categoryId: 'cat-gomlek',
    name: 'Oversize Pamuk Gömlek',
    slug: 'oversize-pamuk-gomlek',
    description: 'Organik pamuklu vual kumaştan düşük omuzlu, bol kesim uzun gömlek.',
    price: 899.9,
    garmentTemplateId: null,
    variants: [
      { id: 'v-12-xs', size: 'XS', stockQuantity: 2 },
      { id: 'v-12-s', size: 'S', stockQuantity: 5 },
      { id: 'v-12-m', size: 'M', stockQuantity: 4 },
      { id: 'v-12-l', size: 'L', stockQuantity: 3 },
      { id: 'v-12-xl', size: 'XL', stockQuantity: 2 },
    ],
    images: [],
    createdAt: '2026-12-01T10:00:00Z',
  },
];

/** Sepet sahte API'si stok ve fiyatı buradan okur (g5-09). */
export function findMockVariant(
  variantId: string,
): { product: ProductDetail; variant: ProductDetail['variants'][number] } | undefined {
  for (const product of mockProducts) {
    const variant = product.variants.find((item) => item.id === variantId);
    if (variant) {
      return { product, variant };
    }
  }
  return undefined;
}

/** Panelde hazır ürün iptalinde düşen stok sahte veride geri eklenir (g7-07). */
export function increaseMockStock(variantId: string, quantity: number): void {
  const found = findMockVariant(variantId);
  if (found) found.variant.stockQuantity += quantity;
}

/**
 * Panel özeti (g7-11): herhangi bir bedeninin stoğu eşikte ya da altında olan ürün sayısı.
 * Sahte vitrin verisinde pasif ürün yoktur; hepsi aktif sayılır.
 */
export function countLowStockMockProducts(sizeQuantity: number): number {
  return mockProducts.filter((product) =>
    product.variants.some((variant) => variant.stockQuantity <= sizeQuantity),
  ).length;
}

function toSummary(product: ProductDetail): ProductSummary {
  const firstImage = [...product.images].sort((a, b) => a.sortOrder - b.sortOrder)[0];
  return {
    id: product.id,
    categoryId: product.categoryId,
    name: product.name,
    slug: product.slug,
    price: product.price,
    imageUrl: firstImage?.url,
    inStock: product.variants.some((variant) => variant.stockQuantity > 0),
  };
}

export const catalogProductHandlers = [
  http.get('*/api/categories', () => {
    const active = mockCategories
      .filter((category) => category.isActive)
      .sort((a, b) => a.sortOrder - b.sortOrder);
    return HttpResponse.json(active);
  }),

  http.get('*/api/products', ({ request }) => {
    const url = new URL(request.url);
    const categorySlug = url.searchParams.get('category');
    const size = url.searchParams.get('size');
    const minPriceRaw = url.searchParams.get('minPrice');
    const maxPriceRaw = url.searchParams.get('maxPrice');
    const sort = url.searchParams.get('sort') ?? 'newest';
    const page = Math.max(1, Number(url.searchParams.get('page') ?? '1') || 1);
    const pageSize = Math.min(
      48,
      Math.max(1, Number(url.searchParams.get('pageSize') ?? '24') || 24),
    );

    const minPrice = minPriceRaw !== null && minPriceRaw !== '' ? Number(minPriceRaw) : undefined;
    const maxPrice = maxPriceRaw !== null && maxPriceRaw !== '' ? Number(maxPriceRaw) : undefined;

    let filtered = [...mockProducts];

    if (categorySlug) {
      const category = mockCategories.find((item) => item.slug === categorySlug);
      filtered = category ? filtered.filter((item) => item.categoryId === category.id) : [];
    }

    if (size) {
      filtered = filtered.filter((item) =>
        item.variants.some((variant) => variant.size === size && variant.stockQuantity > 0),
      );
    }

    if (minPrice !== undefined && !Number.isNaN(minPrice)) {
      filtered = filtered.filter((item) => item.price >= minPrice);
    }

    if (maxPrice !== undefined && !Number.isNaN(maxPrice)) {
      filtered = filtered.filter((item) => item.price <= maxPrice);
    }

    filtered.sort((a, b) => {
      switch (sort) {
        case 'priceAsc':
          return a.price - b.price;
        case 'priceDesc':
          return b.price - a.price;
        case 'nameAsc':
          return a.name.localeCompare(b.name, 'tr');
        case 'newest':
        default:
          return new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime();
      }
    });

    const totalCount = filtered.length;
    const start = (page - 1) * pageSize;
    const items = filtered.slice(start, start + pageSize).map(toSummary);

    const response: ProductPage = {
      items,
      page,
      pageSize,
      totalCount,
    };

    return HttpResponse.json(response);
  }),

  http.get('*/api/products/:id', ({ params }) => {
    const product = mockProducts.find((item) => item.id === params.id || item.slug === params.id);
    if (!product) {
      return HttpResponse.json(
        {
          type: 'https://tools.ietf.org/html/rfc9110#section-15.5.5',
          title: 'Ürün bulunamadı',
          status: 404,
          detail: 'Aradığınız ürün bulunamadı veya kaldırılmış olabilir.',
          code: 'Catalog.ProductNotFound',
        },
        { status: 404 },
      );
    }
    return HttpResponse.json(product);
  }),
];
