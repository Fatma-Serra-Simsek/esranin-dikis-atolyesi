import type {
  CurrentUser,
  CustomOrderStatus,
  OrderItem,
  OrderStatus,
  ShippingAddress,
  ShippingMode,
  CustomOrderStatusChange,
  MeasurementValue,
  OptionGroup,
  Quote,
  SelectedOption,
  TemplateCode,
} from '../generated/model';
import { findMockUser } from './authHandlers';
import { findMockVariant } from './catalog-products';
import type { StoredOrder } from './checkout-handlers';
import type { StoredCustomOrder } from './custom-order-store';

// G7 sahte API'lerinin örnek verisi. Panel ekranları (teklifler, siparişler) ve müşterinin
// Özel dikim sekmesi boş açılmasın diye depolara bir kez eklenir. Gerçek kişi verisi yoktur.

const SEED_FLAG_PREFIX = 'esra.mock.seed.';

/** Örnek veriyi bir kez uygular; uygulandıysa true döner (depo yazılmalıdır). */
export function applySeedOnce(name: string, apply: () => void): boolean {
  try {
    const key = `${SEED_FLAG_PREFIX}${name}`;
    if (window.localStorage.getItem(key)) return false;
    apply();
    window.localStorage.setItem(key, new Date().toISOString());
    return true;
  } catch {
    return false;
  }
}

const SAMPLE_CUSTOMER_ID = '11111111-1111-4111-8111-111111111111';

const SEED_CUSTOMERS: CurrentUser[] = [
  {
    id: 'aaaaaaaa-0000-4000-8000-00000000000b',
    email: 'musteri-b@ornek.test',
    fullName: 'Örnek Müşteri B',
    phone: '+90 555 000 00 02',
    roles: ['Customer'],
  },
  {
    id: 'aaaaaaaa-0000-4000-8000-00000000000c',
    email: 'musteri-c@ornek.test',
    fullName: 'Örnek Müşteri C',
    roles: ['Customer'],
  },
  {
    id: 'aaaaaaaa-0000-4000-8000-00000000000d',
    email: 'musteri-d@ornek.test',
    fullName: 'Örnek Müşteri D',
    phone: '+90 555 000 00 04',
    roles: ['Customer'],
  },
  {
    id: 'aaaaaaaa-0000-4000-8000-00000000000e',
    email: 'musteri-e@ornek.test',
    fullName: 'Örnek Müşteri E',
    roles: ['Customer'],
  },
];

/** Panel sahte API'leri müşteri adını ve iletişimini buradan okur (IUserContactLookup karşılığı). */
export function findMockCustomer(userId: string): CurrentUser | undefined {
  return findMockUser(userId) ?? SEED_CUSTOMERS.find((user) => user.id === userId);
}

export const SEED_CUSTOMER_IDS = {
  a: SAMPLE_CUSTOMER_ID,
  b: SEED_CUSTOMERS[0].id,
  c: SEED_CUSTOMERS[1].id,
  d: SEED_CUSTOMERS[2].id,
  e: SEED_CUSTOMERS[3].id,
} as const;

const GROUP_ORDER: OptionGroup[] = ['collar', 'sleeve', 'length', 'pocket', 'closure'];
const TEMPLATE_NUMBERS: Record<TemplateCode, number> = { SKIRT: 1, DRESS: 2, SHIRT: 3 };
const TEMPLATE_NAMES: Record<TemplateCode, string> = {
  SKIRT: 'Etek',
  DRESS: 'Elbise',
  SHIRT: 'Gömlek',
};

// Kimlikler tailoring-handlers.ts'teki formülle aynıdır (G6 seed'i).
function option(
  code: TemplateCode,
  group: OptionGroup,
  order: number,
  optionCode: string,
  name: string,
): SelectedOption {
  const template = TEMPLATE_NUMBERS[code];
  return {
    id: `7e3a1c10-5d2b-4f6a-9c02-00000000${template}${GROUP_ORDER.indexOf(group) + 1}${String(order).padStart(2, '0')}`,
    group,
    code: optionCode,
    name,
  };
}

const DESIGNS: Record<
  TemplateCode,
  { options: SelectedOption[]; measurements: MeasurementValue[] }
> = {
  DRESS: {
    options: [
      option('DRESS', 'collar', 1, 'round-neck', 'Yuvarlak yaka'),
      option('DRESS', 'sleeve', 1, 'short-sleeve', 'Kısa kol'),
      option('DRESS', 'length', 2, 'midi', 'Midi'),
      option('DRESS', 'pocket', 2, 'side-pocket', 'Yan cep'),
      option('DRESS', 'closure', 1, 'zipper', 'Fermuar'),
    ],
    measurements: [
      { measurementCode: 'bust', valueCm: 90 },
      { measurementCode: 'waist', valueCm: 72 },
      { measurementCode: 'hip', valueCm: 96 },
      { measurementCode: 'shoulder-width', valueCm: 38 },
      { measurementCode: 'shoulder-to-ankle', valueCm: 138 },
    ],
  },
  SHIRT: {
    options: [
      option('SHIRT', 'collar', 1, 'classic-collar', 'Klasik yaka'),
      option('SHIRT', 'sleeve', 3, 'long-sleeve', 'Uzun kol'),
      option('SHIRT', 'length', 1, 'regular', 'Normal'),
      option('SHIRT', 'pocket', 2, 'chest-pocket', 'Göğüs cebi'),
      option('SHIRT', 'closure', 1, 'buttons', 'Düğme'),
    ],
    measurements: [
      { measurementCode: 'bust', valueCm: 92 },
      { measurementCode: 'waist', valueCm: 76 },
      { measurementCode: 'shoulder-width', valueCm: 40 },
      { measurementCode: 'arm-length', valueCm: 60 },
      { measurementCode: 'shirt-length', valueCm: 70 },
    ],
  },
  SKIRT: {
    options: [
      option('SKIRT', 'length', 2, 'midi', 'Midi'),
      option('SKIRT', 'pocket', 1, 'no-pocket', 'Cepsiz'),
      option('SKIRT', 'closure', 1, 'zipper', 'Fermuar'),
    ],
    measurements: [
      { measurementCode: 'waist', valueCm: 70 },
      { measurementCode: 'hip', valueCm: 98 },
      { measurementCode: 'skirt-length', valueCm: 75 },
    ],
  },
};

const FABRICS = {
  bejKeten: { id: 'fab-01', name: 'Bej Keten' },
  lacivertKrep: { id: 'fab-02', name: 'Lacivert Krep' },
  beyazPoplin: { id: 'fab-03', name: 'Beyaz Pamuklu Poplin' },
  yesilViskon: { id: 'fab-09', name: 'Yeşil Viskon' },
} as const;

const HOUR = 60 * 60 * 1000;
const DAY = 24 * HOUR;

function at(offsetMs: number): string {
  return new Date(Date.now() + offsetMs).toISOString();
}

export type SeedCustomOrderInput = {
  key: string;
  number: number;
  userId: string;
  template: TemplateCode;
  fabric: { id: string; name: string };
  createdAgoMs: number;
  /** Teklif: fiyat, teslim süresi, verildiği an (önce) ve geçerlilik sonu (şimdiye göre). */
  quote?: { price: number; deliveryDays: number; note?: string; agoMs: number; validForMs: number };
  /** Sırayla geçilen durumlar ve her birinin ne kadar önce olduğu (teklif sonrası). */
  steps?: { status: CustomOrderStatus; agoMs: number }[];
  trackingNo?: string;
  shippingAddress?: StoredCustomOrder['shippingAddress'];
};

/** Örnek özel sipariş kimliği: c0000000-0000-4000-8000-<anahtar>. */
export function seedCustomOrderId(key: string): string {
  return `c0000000-0000-4000-8000-${key.padStart(12, '0')}`;
}

export function buildSeedCustomOrder(input: SeedCustomOrderInput): StoredCustomOrder {
  const design = DESIGNS[input.template];
  const createdAt = at(-input.createdAgoMs);
  const history: CustomOrderStatusChange[] = [
    { fromStatus: null, toStatus: 'AwaitingQuote', changedAt: createdAt },
  ];
  const quotes: Quote[] = [];
  let status: CustomOrderStatus = 'AwaitingQuote';
  if (input.quote) {
    quotes.push({
      id: `e0000000-0000-4000-8000-${input.key.padStart(12, '0')}`,
      price: input.quote.price,
      deliveryDays: input.quote.deliveryDays,
      note: input.quote.note ?? null,
      validUntil: at(input.quote.validForMs),
      createdAt: at(-input.quote.agoMs),
    });
    history.push({ fromStatus: status, toStatus: 'Quoted', changedAt: at(-input.quote.agoMs) });
    status = 'Quoted';
  }
  for (const step of input.steps ?? []) {
    history.push({ fromStatus: status, toStatus: step.status, changedAt: at(-step.agoMs) });
    status = step.status;
  }
  return {
    id: seedCustomOrderId(input.key),
    userId: input.userId,
    orderNo: `OZ-2026-${String(input.number).padStart(6, '0')}`,
    status,
    design: {
      id: `d0000000-0000-4000-8000-${input.key.padStart(12, '0')}`,
      template: {
        id: `7e3a1c10-5d2b-4f6a-9c01-00000000000${TEMPLATE_NUMBERS[input.template]}`,
        code: input.template,
        name: TEMPLATE_NAMES[input.template],
      },
      fabric: { ...input.fabric },
      selectedOptions: design.options.map((item) => ({ ...item })),
    },
    measurements: design.measurements.map((item) => ({ ...item })),
    shippingAddress: input.shippingAddress ?? null,
    trackingNo: input.trackingNo ?? null,
    quotes,
    statusHistory: history,
    createdAt,
  };
}

/** Ödeme öncesi örnek özel siparişler (g7-06 panel teklifleri, g7-09 müşteri ekranları). */
export function seedCustomOrders(): StoredCustomOrder[] {
  const inputs: SeedCustomOrderInput[] = [
    // 24 saati geçmiş bekleyen talep (BR-02 vurgusu).
    {
      key: '901',
      number: 901,
      userId: SEED_CUSTOMER_IDS.a,
      template: 'DRESS',
      fabric: FABRICS.yesilViskon,
      createdAgoMs: 30 * HOUR,
    },
    {
      key: '902',
      number: 902,
      userId: SEED_CUSTOMER_IDS.b,
      template: 'SHIRT',
      fabric: FABRICS.beyazPoplin,
      createdAgoMs: 5 * HOUR,
    },
    {
      key: '903',
      number: 903,
      userId: SEED_CUSTOMER_IDS.c,
      template: 'SKIRT',
      fabric: FABRICS.lacivertKrep,
      createdAgoMs: 2 * HOUR,
    },
    // Teklifi gelmiş, onay bekleyen sipariş.
    {
      key: '904',
      number: 904,
      userId: SEED_CUSTOMER_IDS.a,
      template: 'DRESS',
      fabric: FABRICS.bejKeten,
      createdAgoMs: 2 * DAY,
      quote: {
        price: 2150,
        deliveryDays: 14,
        note: 'Astar dahil. Cepleri yan dikişe gizliyorum.',
        agoMs: 1 * DAY,
        validForMs: 2 * DAY,
      },
    },
    // Teklifin süresi dolmuş.
    {
      key: '905',
      number: 905,
      userId: SEED_CUSTOMER_IDS.a,
      template: 'SKIRT',
      fabric: FABRICS.lacivertKrep,
      createdAgoMs: 6 * DAY,
      quote: { price: 1480, deliveryDays: 10, agoMs: 5 * DAY, validForMs: -2 * DAY },
    },
    // Onaylanmış, sepete eklenebilir.
    {
      key: '906',
      number: 906,
      userId: SEED_CUSTOMER_IDS.a,
      template: 'SHIRT',
      fabric: FABRICS.beyazPoplin,
      createdAgoMs: 3 * DAY,
      quote: { price: 1750, deliveryDays: 12, agoMs: 2 * DAY, validForMs: 1 * DAY },
      steps: [{ status: 'Approved', agoMs: 1 * DAY }],
    },
  ];
  return inputs.map(buildSeedCustomOrder);
}

function address(fullName: string, district: string): ShippingAddress {
  return {
    fullName,
    phone: '+90 555 000 00 99',
    city: 'İstanbul',
    district,
    addressLine: 'Örnek Mah. Atölye Sk. No:12 D:4',
  };
}

const ADDRESSES = {
  a: address('Örnek Müşteri', 'Kadıköy'),
  b: address('Örnek Müşteri B', 'Beşiktaş'),
  c: address('Örnek Müşteri C', 'Üsküdar'),
  d: address('Örnek Müşteri D', 'Şişli'),
  e: address('Örnek Müşteri E', 'Bakırköy'),
};

/**
 * Ödenmiş örnek özel siparişler (g7-07). Her biri seedOrders()'daki bir siparişin kalemidir;
 * teslimat adresi ödemede siparişten kopyalanmış sayılır.
 */
export function seedPaidCustomOrders(): StoredCustomOrder[] {
  const quoted = (price: number, days: number) => ({
    price,
    deliveryDays: days,
    agoMs: 4 * DAY,
    validForMs: -1 * DAY,
  });
  const inputs: SeedCustomOrderInput[] = [
    {
      key: '907',
      number: 907,
      userId: SEED_CUSTOMER_IDS.b,
      template: 'DRESS',
      fabric: FABRICS.bejKeten,
      createdAgoMs: 5 * DAY,
      quote: quoted(2320, 14),
      steps: [
        { status: 'Approved', agoMs: 3 * DAY },
        { status: 'Paid', agoMs: 1 * DAY },
      ],
      shippingAddress: ADDRESSES.b,
    },
    {
      key: '908',
      number: 908,
      userId: SEED_CUSTOMER_IDS.d,
      template: 'DRESS',
      fabric: FABRICS.yesilViskon,
      createdAgoMs: 9 * DAY,
      quote: quoted(2150, 14),
      steps: [
        { status: 'Approved', agoMs: 7 * DAY },
        { status: 'Paid', agoMs: 6 * DAY },
        { status: 'Cutting', agoMs: 4 * DAY },
        { status: 'Sewing', agoMs: 2 * DAY },
      ],
      shippingAddress: ADDRESSES.d,
    },
    {
      key: '909',
      number: 909,
      userId: SEED_CUSTOMER_IDS.e,
      template: 'SKIRT',
      fabric: FABRICS.lacivertKrep,
      createdAgoMs: 15 * DAY,
      quote: quoted(1560, 10),
      steps: [
        { status: 'Approved', agoMs: 13 * DAY },
        { status: 'Paid', agoMs: 12 * DAY },
        { status: 'Cutting', agoMs: 10 * DAY },
        { status: 'Sewing', agoMs: 6 * DAY },
        { status: 'Shipped', agoMs: 1 * DAY },
      ],
      trackingNo: 'ORNEK654321',
      shippingAddress: ADDRESSES.e,
    },
    {
      key: '910',
      number: 910,
      userId: SEED_CUSTOMER_IDS.a,
      template: 'SHIRT',
      fabric: FABRICS.beyazPoplin,
      createdAgoMs: 4 * DAY,
      quote: quoted(1750, 12),
      steps: [
        { status: 'Approved', agoMs: 2 * DAY },
        { status: 'Paid', agoMs: 6 * HOUR },
      ],
      shippingAddress: ADDRESSES.a,
    },
  ];
  return inputs.map(buildSeedCustomOrder);
}

function productItem(variantId: string, quantity = 1): OrderItem {
  const found = findMockVariant(variantId);
  const unitPrice = found?.product.price ?? 0;
  return {
    kind: 'Product',
    productVariantId: variantId,
    customOrderId: null,
    productName: found?.product.name ?? 'Ürün',
    size: found?.variant.size ?? null,
    unitPrice,
    quantity,
    lineTotal: Math.round(unitPrice * quantity * 100) / 100,
  };
}

function customItem(key: string, number: number, templateName: string, price: number): OrderItem {
  return {
    kind: 'CustomOrder',
    productVariantId: null,
    customOrderId: seedCustomOrderId(key),
    productName: `Özel dikim: ${templateName} (OZ-2026-${String(number).padStart(6, '0')})`,
    size: null,
    unitPrice: price,
    quantity: 1,
    lineTotal: price,
  };
}

type SeedOrderInput = {
  number: number;
  userId: string;
  status: OrderStatus;
  shippingMode: ShippingMode;
  items: OrderItem[];
  /** Siparişin verildiği andaki ayarla hesaplanmış kargo ücreti (gönderim başına 90,00 TL). */
  shippingFee: number;
  createdAgoMs: number;
  trackingNo?: string;
  shippingAddress: ShippingAddress;
};

function buildSeedOrder(input: SeedOrderInput): StoredOrder {
  const subtotal =
    Math.round(input.items.reduce((sum, item) => sum + item.lineTotal, 0) * 100) / 100;
  return {
    id: `0e000000-0000-4000-8000-${String(input.number).padStart(12, '0')}`,
    userId: input.userId,
    cartCleared: true,
    orderNo: `ES-2026-${String(input.number).padStart(6, '0')}`,
    status: input.status,
    shippingMode: input.shippingMode,
    items: input.items,
    subtotal,
    shippingFee: input.shippingFee,
    total: Math.round((subtotal + input.shippingFee) * 100) / 100,
    shippingAddress: input.shippingAddress,
    trackingNo: input.trackingNo ?? null,
    createdAt: at(-input.createdAgoMs),
  };
}

/** Panelin Siparişler ekranı için örnek ödenmiş siparişler (g7-07). */
export function seedOrders(): StoredOrder[] {
  const inputs: SeedOrderInput[] = [
    // Separate: hazır ürün gönderimi 849,90 TL (kargo 90,00), özel dikim 2.320,00 TL (ücretsiz).
    {
      number: 901,
      userId: SEED_CUSTOMER_IDS.b,
      status: 'Paid',
      shippingMode: 'Separate',
      items: [productItem('v-02-s'), customItem('907', 907, 'Elbise', 2320)],
      shippingFee: 90,
      createdAgoMs: 1 * DAY,
      shippingAddress: ADDRESSES.b,
    },
    // Together: hazır ürünler dikimdeki özel siparişi bekler.
    {
      number: 902,
      userId: SEED_CUSTOMER_IDS.d,
      status: 'Paid',
      shippingMode: 'Together',
      items: [productItem('v-01-m'), customItem('908', 908, 'Elbise', 2150)],
      shippingFee: 0,
      createdAgoMs: 6 * DAY,
      shippingAddress: ADDRESSES.d,
    },
    {
      number: 903,
      userId: SEED_CUSTOMER_IDS.c,
      status: 'Preparing',
      shippingMode: 'Together',
      items: [productItem('v-03-s')],
      shippingFee: 90,
      createdAgoMs: 2 * DAY,
      shippingAddress: ADDRESSES.c,
    },
    {
      number: 904,
      userId: SEED_CUSTOMER_IDS.a,
      status: 'Shipped',
      shippingMode: 'Together',
      items: [productItem('v-02-m')],
      shippingFee: 90,
      createdAgoMs: 5 * DAY,
      trackingNo: 'ORNEK123456',
      shippingAddress: ADDRESSES.a,
    },
    // Yalnızca özel dikim: panelin Hazır ürün listesinde görünmez.
    {
      number: 905,
      userId: SEED_CUSTOMER_IDS.e,
      status: 'Paid',
      shippingMode: 'Together',
      items: [customItem('909', 909, 'Etek', 1560)],
      shippingFee: 0,
      createdAgoMs: 12 * DAY,
      shippingAddress: ADDRESSES.e,
    },
    {
      number: 906,
      userId: SEED_CUSTOMER_IDS.a,
      status: 'Cancelled',
      shippingMode: 'Together',
      items: [productItem('v-12-m')],
      shippingFee: 90,
      createdAgoMs: 10 * DAY,
      shippingAddress: ADDRESSES.a,
    },
    {
      number: 907,
      userId: SEED_CUSTOMER_IDS.a,
      status: 'Paid',
      shippingMode: 'Together',
      items: [productItem('v-02-m'), customItem('910', 910, 'Gömlek', 1750)],
      shippingFee: 0,
      createdAgoMs: 6 * HOUR,
      shippingAddress: ADDRESSES.a,
    },
  ];
  return inputs.map(buildSeedOrder);
}
