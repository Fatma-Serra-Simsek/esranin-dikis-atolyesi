import { env } from '@/shared/lib/env';

export type ProblemDetailsPayload = {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
};

export class ApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail?: string;
  readonly code?: string;
  readonly errors?: Record<string, string[]>;
  readonly traceId?: string;

  constructor(params: {
    status: number;
    title: string;
    detail?: string;
    code?: string;
    errors?: Record<string, string[]>;
    traceId?: string;
  }) {
    super(params.detail ?? params.title);
    this.name = 'ApiError';
    this.status = params.status;
    this.title = params.title;
    this.detail = params.detail;
    this.code = params.code;
    this.errors = params.errors;
    this.traceId = params.traceId;
  }
}

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError;
}

export type ErrorType<TError = unknown> = TError extends never ? ApiError : ApiError;

type AccessTokenProvider = () => string | null;
type UnauthorizedHandler = () => void;

let accessTokenProvider: AccessTokenProvider = () => null;
let unauthorizedHandler: UnauthorizedHandler | null = null;

export function getAccessToken(): string | null {
  return accessTokenProvider();
}

export function configureHttpAuth(handlers: {
  getAccessToken: AccessTokenProvider;
  onUnauthorized?: UnauthorizedHandler;
}): void {
  accessTokenProvider = handlers.getAccessToken;
  unauthorizedHandler = handlers.onUnauthorized ?? null;
}

/** Misafir sepeti anahtarı başlığı (sözleşme: Cart uçları). */
export const GUEST_TOKEN_HEADER = 'X-Guest-Token';

type GuestTokenStore = {
  read: () => string | null;
  write: (token: string) => void;
};

let guestTokenStore: GuestTokenStore | null = null;

/** Sepet feature'ı misafir anahtarının nerede saklanacağını buradan bildirir (g5-09). */
export function configureGuestToken(store: GuestTokenStore): void {
  guestTokenStore = store;
}

const PUBLIC_AUTH_PATHS = new Set(['/api/auth/login', '/api/auth/register']);

/** Göreli API yolunu VITE_API_BASE_URL ile birleştirir (akışlı uçlar için de kullanılır). */
export function buildApiUrl(url: string): string {
  if (/^https?:\/\//i.test(url)) {
    return url;
  }
  const base = env.apiBaseUrl.replace(/\/+$/, '');
  const path = url.startsWith('/') ? url : `/${url}`;
  return `${base}${path}`;
}

function extractPathname(url: string): string {
  try {
    return new URL(url, env.apiBaseUrl).pathname;
  } catch {
    return url;
  }
}

async function parseErrorResponse(response: Response): Promise<ApiError> {
  const contentType = response.headers.get('content-type') ?? '';
  const isProblemJson =
    contentType.includes('application/problem+json') || contentType.includes('application/json');

  if (isProblemJson) {
    try {
      const data = (await response.json()) as ProblemDetailsPayload;
      return new ApiError({
        status: data.status ?? response.status,
        title: data.title ?? 'Bir hata oluştu',
        detail: data.detail,
        code: data.code,
        errors: data.errors,
        traceId: data.traceId,
      });
    } catch {
      // JSON ayrıştırılamazsa varsayılan hataya düş.
    }
  }

  return new ApiError({
    status: response.status,
    title: response.statusText || 'İstek başarısız oldu',
  });
}

export async function httpClient<T>(url: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers);

  if (
    options.body !== undefined &&
    !(options.body instanceof FormData) &&
    !(options.body instanceof URLSearchParams) &&
    !headers.has('Content-Type')
  ) {
    headers.set('Content-Type', 'application/json');
  }

  const token = getAccessToken();
  if (token && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  // Oturum yokken misafir sepeti anahtarı her istekte gönderilir.
  if (!token && guestTokenStore && !headers.has(GUEST_TOKEN_HEADER)) {
    const guestToken = guestTokenStore.read();
    if (guestToken) {
      headers.set(GUEST_TOKEN_HEADER, guestToken);
    }
  }

  const fullUrl = buildApiUrl(url);
  const response = await fetch(fullUrl, {
    ...options,
    headers,
  });

  const newGuestToken = response.headers.get(GUEST_TOKEN_HEADER);
  if (newGuestToken && guestTokenStore) {
    guestTokenStore.write(newGuestToken);
  }

  if (!response.ok) {
    const apiError = await parseErrorResponse(response);
    const pathname = extractPathname(fullUrl);
    if (response.status === 401 && !PUBLIC_AUTH_PATHS.has(pathname)) {
      unauthorizedHandler?.();
    }
    throw apiError;
  }

  if (response.status === 204 || response.status === 205) {
    return undefined as T;
  }

  const text = await response.text();
  if (!text) {
    return undefined as T;
  }

  const contentType = response.headers.get('content-type') ?? '';
  if (contentType.includes('application/json') || contentType.includes('+json')) {
    return JSON.parse(text) as T;
  }

  return text as T;
}
