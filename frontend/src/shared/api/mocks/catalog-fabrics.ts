import { http, HttpResponse } from 'msw';
import {
  StretchLevel,
  ThicknessLevel,
  type FabricDetail,
  type FabricPage,
  type FabricSummary,
} from '../generated/model';

const mockFabrics: FabricDetail[] = [
  {
    id: 'fab-01',
    name: 'Bej Keten',
    type: 'Keten',
    color: 'Bej',
    composition: '%100 keten',
    stretchLevel: StretchLevel.Low,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 320,
    careInstructions: '30 derecede yıkayın, ters ütüleyin.',
    stockMeters: 18,
    images: [],
  },
  {
    id: 'fab-02',
    name: 'Lacivert Krep',
    type: 'Krep',
    color: 'Lacivert',
    composition: '%95 polyester, %5 elastan',
    stretchLevel: StretchLevel.Medium,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 280,
    careInstructions: 'Hassas programda 30 derecede yıkayın, asarak kurutun.',
    stockMeters: 24,
    images: [],
  },
  {
    id: 'fab-03',
    name: 'Beyaz Pamuklu Poplin',
    type: 'Pamuklu',
    color: 'Beyaz',
    composition: '%100 pamuk',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 190,
    careInstructions: '40 derecede yıkanabilir, orta ısıda ütüleyin.',
    stockMeters: 30,
    images: [],
  },
  {
    id: 'fab-04',
    name: 'Gri Yünlü Kaşe',
    type: 'Yünlü',
    color: 'Gri',
    composition: '%70 yün, %30 polyester',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thick,
    pricePerMeter: 450,
    careInstructions: 'Yalnızca kuru temizleme önerilir.',
    stockMeters: 12,
    images: [],
  },
  {
    id: 'fab-05',
    name: 'Siyah Krep',
    type: 'Krep',
    color: 'Siyah',
    composition: '%96 viskon, %4 elastan',
    stretchLevel: StretchLevel.Medium,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 280,
    careInstructions: '30 derecede tersten yıkayın.',
    stockMeters: 0,
    images: [],
  },
  {
    id: 'fab-06',
    name: 'Mavi Pamuklu',
    type: 'Pamuklu',
    color: 'Mavi',
    composition: '%100 organik pamuk',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 190,
    careInstructions: '30 derecede yıkayın, nemliyken ütüleyin.',
    stockMeters: 22,
    images: [],
  },
  {
    id: 'fab-07',
    name: 'Ekru Ham Keten',
    type: 'Keten',
    color: 'Ekru',
    composition: '%85 keten, %15 pamuk',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 340,
    careInstructions: 'Soğuk suda elde veya hassas programda yıkayın.',
    stockMeters: 15,
    images: [],
  },
  {
    id: 'fab-08',
    name: 'Bordo İpek Saten',
    type: 'Saten',
    color: 'Bordo',
    composition: '%100 viskon saten',
    stretchLevel: StretchLevel.Low,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 390,
    careInstructions: 'Elde soğuk suda yıkayın, düşük ısıda ütüleyin.',
    stockMeters: 9,
    images: [],
  },
  {
    id: 'fab-09',
    name: 'Yeşil Viskon',
    type: 'Viskon',
    color: 'Yeşil',
    composition: '%100 viskon',
    stretchLevel: StretchLevel.Low,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 210,
    careInstructions: '30 derecede yıkayın, kurutma makinesi kullanmayın.',
    stockMeters: 26,
    images: [],
  },
  {
    id: 'fab-10',
    name: 'Kırmızı Şifon',
    type: 'Şifon',
    color: 'Kırmızı',
    composition: '%100 polyester şifon',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 175,
    careInstructions: 'Elde yıkayın, buharlı ütü ile uzaktan düzeltin.',
    stockMeters: 0,
    images: [],
  },
  {
    id: 'fab-11',
    name: 'Siyah Yünlü Kaşe',
    type: 'Yünlü',
    color: 'Siyah',
    composition: '%80 yün, %20 kaşmir',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thick,
    pricePerMeter: 580,
    careInstructions: 'Kuru temizleme.',
    stockMeters: 8,
    images: [],
  },
  {
    id: 'fab-12',
    name: 'Bej Pamuklu Vual',
    type: 'Pamuklu',
    color: 'Bej',
    composition: '%100 pamuk',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 160,
    careInstructions: '30 derecede yıkayın.',
    stockMeters: 35,
    images: [],
  },
  {
    id: 'fab-13',
    name: 'Lacivert Denim',
    type: 'Denim',
    color: 'Lacivert',
    composition: '%97 pamuk, %3 elastan',
    stretchLevel: StretchLevel.Medium,
    thicknessLevel: ThicknessLevel.Thick,
    pricePerMeter: 295,
    careInstructions: '30 derecede ters çevirerek yıkayın.',
    stockMeters: 19,
    images: [],
  },
  {
    id: 'fab-14',
    name: 'Ekru Mat Saten',
    type: 'Saten',
    color: 'Ekru',
    composition: '%95 polyester, %5 elastan',
    stretchLevel: StretchLevel.High,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 360,
    careInstructions: 'Hassas yıkama, düşük ısı.',
    stockMeters: 14,
    images: [],
  },
  {
    id: 'fab-15',
    name: 'Gri Viskon Krep',
    type: 'Viskon',
    color: 'Gri',
    composition: '%92 viskon, %8 elastan',
    stretchLevel: StretchLevel.High,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 245,
    careInstructions: '30 derecede yıkayın.',
    stockMeters: 21,
    images: [],
  },
  {
    id: 'fab-16',
    name: 'Yeşil Keten',
    type: 'Keten',
    color: 'Yeşil',
    composition: '%100 keten',
    stretchLevel: StretchLevel.Low,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 330,
    careInstructions: '30 derecede yıkayın, gölgede kurutun.',
    stockMeters: 11,
    images: [],
  },
  {
    id: 'fab-17',
    name: 'Beyaz Şifon',
    type: 'Şifon',
    color: 'Beyaz',
    composition: '%100 ipek görünümlü polyester',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 165,
    careInstructions: 'Elde yıkayın.',
    stockMeters: 28,
    images: [],
  },
  {
    id: 'fab-18',
    name: 'Bordo Kadife',
    type: 'Kadife',
    color: 'Bordo',
    composition: '%75 pamuk, %25 poliamid',
    stretchLevel: StretchLevel.None,
    thicknessLevel: ThicknessLevel.Thick,
    pricePerMeter: 490,
    careInstructions: 'Kuru temizleme önerilir.',
    stockMeters: 0,
    images: [],
  },
  {
    id: 'fab-19',
    name: 'Mavi Süprem Penye',
    type: 'Penye',
    color: 'Mavi',
    composition: '%100 penye pamuk',
    stretchLevel: StretchLevel.Low,
    thicknessLevel: ThicknessLevel.Thin,
    pricePerMeter: 145,
    careInstructions: '40 derecede yıkayın.',
    stockMeters: 40,
    images: [],
  },
  {
    id: 'fab-20',
    name: 'Kırmızı Krep',
    type: 'Krep',
    color: 'Kırmızı',
    composition: '%94 polyester, %6 elastan',
    stretchLevel: StretchLevel.Medium,
    thicknessLevel: ThicknessLevel.Medium,
    pricePerMeter: 275,
    careInstructions: '30 derecede hassas yıkama.',
    stockMeters: 16,
    images: [],
  },
];

/** Özel dikim sahte API'si teklif talebinde kumaşı buradan okur (g6-07). */
export function findMockFabric(id: string): FabricDetail | undefined {
  return mockFabrics.find((item) => item.id === id);
}

/** Panel özeti (g7-11): stoğu eşikte ya da altında (metre) olan kumaş sayısı. Sahte veride hepsi aktiftir. */
export function countLowStockMockFabrics(fabricMeters: number): number {
  return mockFabrics.filter((fabric) => fabric.stockMeters <= fabricMeters).length;
}

function toSummary(fabric: FabricDetail): FabricSummary {
  const firstImage = [...fabric.images].sort((a, b) => a.sortOrder - b.sortOrder)[0];
  return {
    id: fabric.id,
    name: fabric.name,
    type: fabric.type,
    color: fabric.color,
    composition: fabric.composition,
    stretchLevel: fabric.stretchLevel,
    thicknessLevel: fabric.thicknessLevel,
    pricePerMeter: fabric.pricePerMeter,
    imageUrl: firstImage?.url,
    inStock: fabric.stockMeters > 0,
  };
}

export const catalogFabricHandlers = [
  http.get('*/api/fabrics', ({ request }) => {
    const url = new URL(request.url);
    const type = url.searchParams.get('type');
    const color = url.searchParams.get('color');
    const composition = url.searchParams.get('composition');
    const minPriceRaw = url.searchParams.get('minPrice');
    const maxPriceRaw = url.searchParams.get('maxPrice');
    const page = Math.max(1, Number(url.searchParams.get('page') ?? '1') || 1);
    const pageSize = Math.min(
      48,
      Math.max(1, Number(url.searchParams.get('pageSize') ?? '24') || 24),
    );

    const minPrice = minPriceRaw !== null && minPriceRaw !== '' ? Number(minPriceRaw) : undefined;
    const maxPrice = maxPriceRaw !== null && maxPriceRaw !== '' ? Number(maxPriceRaw) : undefined;

    let filtered = [...mockFabrics];

    if (type) {
      filtered = filtered.filter((item) => item.type === type);
    }

    if (color) {
      filtered = filtered.filter((item) => item.color === color);
    }

    if (composition) {
      const needle = composition.trim().toLocaleLowerCase('tr');
      filtered = filtered.filter((item) =>
        item.composition.toLocaleLowerCase('tr').includes(needle),
      );
    }

    if (minPrice !== undefined && !Number.isNaN(minPrice)) {
      filtered = filtered.filter((item) => item.pricePerMeter >= minPrice);
    }

    if (maxPrice !== undefined && !Number.isNaN(maxPrice)) {
      filtered = filtered.filter((item) => item.pricePerMeter <= maxPrice);
    }

    filtered.sort((a, b) => a.name.localeCompare(b.name, 'tr'));

    const totalCount = filtered.length;
    const start = (page - 1) * pageSize;
    const items = filtered.slice(start, start + pageSize).map(toSummary);

    const response: FabricPage = {
      items,
      page,
      pageSize,
      totalCount,
    };

    return HttpResponse.json(response);
  }),

  http.get('*/api/fabrics/:id', ({ params }) => {
    const fabric = mockFabrics.find((item) => item.id === params.id);
    if (!fabric) {
      return HttpResponse.json(
        {
          type: 'https://tools.ietf.org/html/rfc9110#section-15.5.5',
          title: 'Kumaş bulunamadı',
          status: 404,
          detail: 'Aradığınız kumaş bulunamadı veya kaldırılmış olabilir.',
          code: 'Catalog.FabricNotFound',
        },
        { status: 404 },
      );
    }
    return HttpResponse.json(fabric);
  }),
];
