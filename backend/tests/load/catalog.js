// Katalog uçlarının yük testi (NFR-01: 200 eşzamanlı kullanıcıda p95 < 500 ms).
// Yerelde çalışır, CI'da çalışmaz. Çalıştırma adımları ve sonuçlar: docs/raporlar/performans.md
import http from 'k6/http';
import { check, fail, sleep } from 'k6';
import exec from 'k6/execution';
import { Trend } from 'k6/metrics';

const VIRTUAL_USERS = 200;
const RAMP_UP_SECONDS = 30;
const STEADY_SECONDS = 120;
const RAMP_DOWN_SECONDS = 10;
const PAUSE_SECONDS = 1;

export const options = {
  scenarios: {
    catalog: {
      executor: 'ramping-vus',
      startVUs: 0,
      stages: [
        { duration: `${RAMP_UP_SECONDS}s`, target: VIRTUAL_USERS },
        { duration: `${STEADY_SECONDS}s`, target: VIRTUAL_USERS },
        { duration: `${RAMP_DOWN_SECONDS}s`, target: 0 },
      ],
    },
  },
  // Yalnızca sabit yük aşaması ölçülür; ısıtma, artış ve iniş sonuca karışmaz.
  thresholds: {
    'http_req_duration{phase:steady}': ['p(95)<500'],
    'http_req_failed{phase:steady}': ['rate<0.01'],
  },
  summaryTrendStats: ['avg', 'med', 'p(95)', 'p(99)', 'max', 'count'],
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5080';

const PRODUCT_QUERIES = [
  '',
  '?sort=priceAsc',
  '?sort=priceDesc&page=2&pageSize=6',
  '?sort=nameAsc&pageSize=48',
  '?size=M',
  '?size=38&sort=priceAsc',
  '?minPrice=500&maxPrice=1500',
  '?category=elbiseler',
  '?category=elbiseler&size=M&minPrice=500&maxPrice=2000',
];

const FABRIC_QUERIES = [
  '',
  '?type=Keten',
  '?color=Bej',
  '?composition=pamuk',
  '?minPrice=200&maxPrice=400',
  '?type=Pamuklu&composition=pamuk&maxPrice=500',
];

// Uç başına süre, yalnızca sabit yük aşamasında toplanır.
const steadyDuration = {
  categories: new Trend('steady_categories', true),
  products: new Trend('steady_products', true),
  productDetail: new Trend('steady_product_detail', true),
  fabrics: new Trend('steady_fabrics', true),
  fabricDetail: new Trend('steady_fabric_detail', true),
};

// Ölçümden önce: API'nin açılmasını (seed dahil) bekler, kimlikleri okur ve uçları ısıtır.
export function setup() {
  waitUntilReady();

  const productIds = readIds('/api/products?pageSize=48');
  const fabricIds = readIds('/api/fabrics?pageSize=48');

  const urls = [
    '/api/categories',
    ...PRODUCT_QUERIES.map((query) => `/api/products${query}`),
    ...FABRIC_QUERIES.map((query) => `/api/fabrics${query}`),
    ...productIds.map((id) => `/api/products/${id}`),
    ...fabricIds.map((id) => `/api/fabrics/${id}`),
  ];
  for (let round = 0; round < 3; round++) {
    for (const url of urls) {
      const response = http.get(`${BASE_URL}${url}`);
      if (response.status !== 200) {
        fail(`Isıtma isteği başarısız: ${url} (${response.status})`);
      }
    }
  }

  return { productIds, fabricIds };
}

export default function ({ productIds, fabricIds }) {
  request('categories', '/api/categories');
  request('products', `/api/products${pick(PRODUCT_QUERIES)}`);
  request('productDetail', `/api/products/${pick(productIds)}`);
  request('fabrics', `/api/fabrics${pick(FABRIC_QUERIES)}`);
  request('fabricDetail', `/api/fabrics/${pick(fabricIds)}`);
}

function request(endpoint, path) {
  const phase = currentPhase();
  const response = http.get(`${BASE_URL}${path}`, { tags: { name: endpoint, phase } });
  check(response, { 'durum 200': (r) => r.status === 200 });
  if (phase === 'steady') {
    steadyDuration[endpoint].add(response.timings.duration);
  }
  sleep(PAUSE_SECONDS);
}

function currentPhase() {
  const elapsedSeconds = (Date.now() - exec.scenario.startTime) / 1000;
  if (elapsedSeconds < RAMP_UP_SECONDS) {
    return 'rampUp';
  }
  return elapsedSeconds < RAMP_UP_SECONDS + STEADY_SECONDS ? 'steady' : 'rampDown';
}

function waitUntilReady() {
  for (let attempt = 0; attempt < 30; attempt++) {
    if (http.get(`${BASE_URL}/health`).status === 200) {
      return;
    }
    sleep(1);
  }
  fail(`API hazır değil: ${BASE_URL}/health`);
}

function readIds(path) {
  const response = http.get(`${BASE_URL}${path}`);
  const ids = response.status === 200 ? response.json('items').map((item) => item.id) : [];
  if (ids.length === 0) {
    fail(`Kayıt bulunamadı: ${path}. Seed verisi yüklü mü?`);
  }
  return ids;
}

function pick(items) {
  return items[Math.floor(Math.random() * items.length)];
}
