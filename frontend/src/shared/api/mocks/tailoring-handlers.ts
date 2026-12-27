import { http, HttpResponse } from 'msw';
import type {
  CreateCustomOrderRequest,
  CustomOrderPage,
  GarmentTemplate,
  OptionGroup,
  TemplateCode,
  TemplateOption,
  TemplateOptions,
} from '../generated/model';
import { findMockFabric } from './catalog-fabrics';
import { currentUserId, problem, unauthorized } from './checkout-handlers';
import { withPaidOrder } from './paid-order';
import {
  latestQuote,
  readCustomOrderStore,
  toCustomOrderDetail,
  toCustomOrderSummary,
  writeCustomOrderStore,
  type StoredCustomOrder,
} from './custom-order-store';
import {
  MOCK_TEMPLATE_MEASUREMENTS,
  measurementName,
  toValueMap,
  validateForTemplate,
  validationProblem,
} from './measurement-handlers';

// Özel dikim sahte API'si (g6-07): şablonlar, seçenekler, teklif talebi ve özel sipariş okuma.
// Durum tutar (localStorage) ve sunucunun Builder ile Strategy kurallarını uygular.

const DEFAULT_PAGE_SIZE = 20;
const MAX_PAGE_SIZE = 48;

const GROUP_ORDER: OptionGroup[] = ['collar', 'sleeve', 'length', 'pocket', 'closure'];
const GROUP_NAMES: Record<OptionGroup, string> = {
  collar: 'Yaka',
  sleeve: 'Kol',
  length: 'Boy',
  pocket: 'Cep',
  closure: 'Kapama',
};

type TemplateSeed = {
  number: number;
  code: TemplateCode;
  name: string;
  groups: Partial<Record<OptionGroup, [string, string][]>>;
  conditional: {
    group: OptionGroup;
    optionCode: string;
    measurementCode: string;
    message: string;
  }[];
};

// Sabit kimlikler ve seçenek tablosu G6 ortak kararlarındandır; seed'le (g6-02) aynıdır.
const TEMPLATES: TemplateSeed[] = [
  {
    number: 1,
    code: 'SKIRT',
    name: 'Etek',
    groups: {
      length: [
        ['mini', 'Mini'],
        ['midi', 'Midi'],
        ['maxi', 'Maxi'],
      ],
      pocket: [
        ['no-pocket', 'Cepsiz'],
        ['side-pocket', 'Yan cep'],
      ],
      closure: [
        ['zipper', 'Fermuar'],
        ['buttons', 'Düğme'],
      ],
    },
    conditional: [],
  },
  {
    number: 2,
    code: 'DRESS',
    name: 'Elbise',
    groups: {
      collar: [
        ['round-neck', 'Yuvarlak yaka'],
        ['v-neck', 'V yaka'],
        ['square-neck', 'Kare yaka'],
      ],
      sleeve: [
        ['short-sleeve', 'Kısa kol'],
        ['long-sleeve', 'Uzun kol'],
        ['sleeveless', 'Kolsuz'],
      ],
      length: [
        ['mini', 'Mini'],
        ['midi', 'Midi'],
        ['maxi', 'Maxi'],
      ],
      pocket: [
        ['no-pocket', 'Cepsiz'],
        ['side-pocket', 'Yan cep'],
      ],
      closure: [
        ['zipper', 'Fermuar'],
        ['buttons', 'Düğme'],
      ],
    },
    conditional: [
      {
        group: 'sleeve',
        optionCode: 'long-sleeve',
        measurementCode: 'arm-length',
        message: 'Uzun kol seçtiğiniz için kol boyu zorunlu.',
      },
    ],
  },
  {
    number: 3,
    code: 'SHIRT',
    name: 'Gömlek',
    groups: {
      collar: [
        ['classic-collar', 'Klasik yaka'],
        ['mandarin-collar', 'Hakim yaka'],
        ['camp-collar', 'Apaş yaka'],
      ],
      sleeve: [
        ['short-sleeve', 'Kısa kol'],
        ['three-quarter-sleeve', 'Truvakar kol'],
        ['long-sleeve', 'Uzun kol'],
      ],
      length: [
        ['regular', 'Normal'],
        ['cropped', 'Kısa'],
        ['tunic', 'Tunik'],
      ],
      pocket: [
        ['no-pocket', 'Cepsiz'],
        ['chest-pocket', 'Göğüs cebi'],
      ],
      closure: [
        ['buttons', 'Düğme'],
        ['hidden-placket', 'Gizli pat'],
      ],
    },
    conditional: [
      {
        group: 'length',
        optionCode: 'tunic',
        measurementCode: 'hip',
        message: 'Tunik boy seçtiğiniz için kalça çevresi zorunlu.',
      },
    ],
  },
];

const templateId = (number: number) => `7e3a1c10-5d2b-4f6a-9c01-00000000000${number}`;
// Seçenek kimlikleri: 7e3a1c10-5d2b-4f6a-9c02-00000000TGNN (T: şablon, G: grup 1–5, NN: sıra).
const optionId = (template: number, group: OptionGroup, order: number) =>
  `7e3a1c10-5d2b-4f6a-9c02-00000000${template}${GROUP_ORDER.indexOf(group) + 1}${String(order).padStart(2, '0')}`;

type MockOption = TemplateOption & { group: OptionGroup };

function toTemplate(seed: TemplateSeed): GarmentTemplate {
  return { id: templateId(seed.number), code: seed.code, name: seed.name };
}

function optionsOf(seed: TemplateSeed): MockOption[] {
  return GROUP_ORDER.flatMap((group) =>
    (seed.groups[group] ?? []).map(([code, name], index) => ({
      id: optionId(seed.number, group, index + 1),
      group,
      code,
      name,
    })),
  );
}

function findTemplate(id: string): TemplateSeed | undefined {
  return TEMPLATES.find((seed) => templateId(seed.number) === id);
}

function toTemplateOptions(seed: TemplateSeed): TemplateOptions {
  const options = optionsOf(seed);
  return {
    template: toTemplate(seed),
    optionGroups: GROUP_ORDER.filter((group) => seed.groups[group]).map((group) => ({
      group,
      options: options
        .filter((option) => option.group === group)
        .map(({ id, code, name }) => ({ id, code, name })),
    })),
    measurements: Object.entries(MOCK_TEMPLATE_MEASUREMENTS[seed.code]).map(([code, spec]) => ({
      measurementCode: code,
      isRequired: spec.required,
    })),
  };
}

/** Builder kuralları: seçenekler (BR-07) ve zorunlu ya da koşullu zorunlu ölçüler. */
function validateDesign(
  seed: TemplateSeed,
  optionIds: string[],
  values: Record<string, number>,
): { errors: Record<string, string[]>; selected: MockOption[] } {
  const errors: Record<string, string[]> = {};
  const add = (key: string, message: string) => {
    errors[key] = [...(errors[key] ?? []), message];
  };
  const options = optionsOf(seed);
  const selected: MockOption[] = [];
  for (const id of new Set(optionIds)) {
    const option = options.find((candidate) => candidate.id === id);
    if (!option) add('optionIds', 'Seçilen seçenek bu modele ait değil.');
    else selected.push(option);
  }
  const groups = selected.map((option) => option.group);
  if (new Set(groups).size !== groups.length) {
    add('optionIds', 'Aynı gruptan yalnızca bir seçenek seçilebilir.');
  }
  for (const group of GROUP_ORDER) {
    if (seed.groups[group] && !groups.includes(group))
      add('optionIds', `${GROUP_NAMES[group]} seçilmedi.`);
  }
  for (const [code, spec] of Object.entries(MOCK_TEMPLATE_MEASUREMENTS[seed.code])) {
    if (spec.required && values[code] === undefined) {
      add(`measurements.${code}`, `${measurementName(code)} zorunlu.`);
    }
  }
  for (const rule of seed.conditional) {
    const isSelected = selected.some(
      (option) => option.group === rule.group && option.code === rule.optionCode,
    );
    if (isSelected && values[rule.measurementCode] === undefined) {
      add(`measurements.${rule.measurementCode}`, rule.message);
    }
  }
  return { errors, selected };
}

export const tailoringHandlers = [
  http.get('*/api/design/templates', () => HttpResponse.json(TEMPLATES.map(toTemplate))),

  http.get('*/api/design/templates/:id/options', ({ params }) => {
    const seed = findTemplate(String(params.id));
    if (!seed) return problem(404, 'Bulunamadı', 'Model bulunamadı.', 'Tailoring.TemplateNotFound');
    return HttpResponse.json(toTemplateOptions(seed));
  }),

  // Teklif talebi: sunucudaki sırayla şablon, kumaş, Builder ve Strategy denetlenir; adres alınmaz.
  http.post('*/api/custom-orders', async ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const body = (await request.json()) as Partial<CreateCustomOrderRequest>;

    const seed = findTemplate(String(body.templateId ?? ''));
    if (!seed) return problem(404, 'Bulunamadı', 'Model bulunamadı.', 'Tailoring.TemplateNotFound');

    const fabric = findMockFabric(String(body.fabricId ?? ''));
    if (!fabric) {
      return problem(404, 'Bulunamadı', 'Kumaş bulunamadı.', 'Catalog.FabricNotFound');
    }
    if (fabric.stockMeters <= 0) {
      return validationProblem({ fabricId: ['Bu kumaş şu an stokta yok.'] });
    }

    const measurements = Array.isArray(body.measurements) ? body.measurements : [];
    const values = toValueMap(measurements);
    const optionIds = Array.isArray(body.optionIds) ? body.optionIds : [];
    const design = validateDesign(seed, optionIds, values);
    if (Object.keys(design.errors).length > 0) return validationProblem(design.errors);

    const measurementErrors = validateForTemplate(seed.code, values, 'measurements.');
    if (Object.keys(measurementErrors).length > 0) return validationProblem(measurementErrors);

    const store = readCustomOrderStore();
    store.sequence += 1;
    const now = new Date();
    const order: StoredCustomOrder = {
      id: crypto.randomUUID(),
      userId,
      orderNo: `OZ-${now.getFullYear()}-${String(store.sequence).padStart(6, '0')}`,
      status: 'AwaitingQuote',
      design: {
        id: crypto.randomUUID(),
        template: toTemplate(seed),
        fabric: { id: fabric.id, name: fabric.name },
        selectedOptions: design.selected.map(({ id, group, code, name }) => ({
          id,
          group,
          code,
          name,
        })),
      },
      measurements: measurements.map(({ measurementCode, valueCm }) => ({
        measurementCode,
        valueCm,
      })),
      shippingAddress: null,
      trackingNo: null,
      quotes: [],
      statusHistory: [
        { fromStatus: null, toStatus: 'AwaitingQuote', changedAt: now.toISOString() },
      ],
      createdAt: now.toISOString(),
    };
    store.orders.push(order);
    writeCustomOrderStore(store);
    return HttpResponse.json(toCustomOrderDetail(order), { status: 201 });
  }),

  http.get('*/api/custom-orders', ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const url = new URL(request.url);
    const page = Math.max(1, Number(url.searchParams.get('page')) || 1);
    const pageSize = Math.min(
      MAX_PAGE_SIZE,
      Math.max(1, Number(url.searchParams.get('pageSize')) || DEFAULT_PAGE_SIZE),
    );
    const orders = readCustomOrderStore()
      .orders.filter((order) => order.userId === userId)
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
    const response: CustomOrderPage = {
      items: orders.slice((page - 1) * pageSize, page * pageSize).map(toCustomOrderSummary),
      page,
      pageSize,
      totalCount: orders.length,
    };
    return HttpResponse.json(response);
  }),

  http.get('*/api/custom-orders/:id', ({ request, params }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const order = readCustomOrderStore().orders.find(
      (item) => item.id === params.id && item.userId === userId,
    );
    if (!order) {
      return problem(
        404,
        'Bulunamadı',
        'Özel sipariş bulunamadı.',
        'Tailoring.CustomOrderNotFound',
      );
    }
    return HttpResponse.json(withPaidOrder(toCustomOrderDetail(order)));
  }),
  // g7-09: müşterinin teklifi onaylaması ve reddetmesi (kurallar g7-02 ile aynı).
  http.post('*/api/custom-orders/:id/approve', ({ request, params }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const store = readCustomOrderStore();
    const order = store.orders.find((item) => item.id === params.id && item.userId === userId);
    if (!order) return customOrderNotFound();
    if (order.status !== 'Quoted') return quoteTransitionConflict();
    const quote = latestQuote(order);
    if (!quote || new Date(quote.validUntil).getTime() <= Date.now()) {
      return problem(
        409,
        'Çakışma',
        "Teklifin süresi doldu; Esra'dan yeni teklif isteyin.",
        'Tailoring.QuoteExpired',
      );
    }
    changeStatus(order, 'Approved');
    writeCustomOrderStore(store);
    return HttpResponse.json(toCustomOrderDetail(order));
  }),

  http.post('*/api/custom-orders/:id/reject', ({ request, params }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const store = readCustomOrderStore();
    const order = store.orders.find((item) => item.id === params.id && item.userId === userId);
    if (!order) return customOrderNotFound();
    if (order.status !== 'Quoted') return quoteTransitionConflict();
    changeStatus(order, 'Rejected');
    writeCustomOrderStore(store);
    return HttpResponse.json(toCustomOrderDetail(order));
  }),
];

function customOrderNotFound() {
  return problem(404, 'Bulunamadı', 'Özel sipariş bulunamadı.', 'Tailoring.CustomOrderNotFound');
}

function quoteTransitionConflict() {
  return problem(
    409,
    'Çakışma',
    'Bu teklif artık onaylanamaz ya da reddedilemez.',
    'Tailoring.InvalidStatusTransition',
  );
}

function changeStatus(order: StoredCustomOrder, status: StoredCustomOrder['status']): void {
  order.statusHistory.push({
    fromStatus: order.status,
    toStatus: status,
    changedAt: new Date().toISOString(),
  });
  order.status = status;
}
