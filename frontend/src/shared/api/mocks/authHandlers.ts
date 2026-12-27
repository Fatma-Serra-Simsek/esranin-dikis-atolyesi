import { HttpResponse, http } from 'msw';
import type {
  AuthResponse,
  CurrentUser,
  LoginRequest,
  RegisterRequest,
} from '@/shared/api/generated/model';

type MockAccount = {
  user: CurrentUser;
  password: string;
};

type MockTokenPayload = {
  user: CurrentUser;
  exp: number;
};

const SESSION_DURATION_MS = 60 * 60 * 1000; // 1 saat

const mockAccounts = new Map<string, MockAccount>([
  [
    'musteri@ornek.test',
    {
      password: 'Deneme123',
      user: {
        id: '11111111-1111-4111-8111-111111111111',
        email: 'musteri@ornek.test',
        fullName: 'Örnek Müşteri',
        phone: '+90 555 000 00 01',
        roles: ['Customer'],
      },
    },
  ],
  [
    'esra@ornek.test',
    {
      password: 'Deneme123',
      user: {
        id: '22222222-2222-4222-8222-222222222222',
        email: 'esra@ornek.test',
        fullName: 'Esra',
        roles: ['Workshop'],
      },
    },
  ],
  [
    'admin@ornek.test',
    {
      password: 'Deneme123',
      user: {
        id: '33333333-3333-4333-8333-333333333333',
        email: 'admin@ornek.test',
        fullName: 'Admin',
        roles: ['Admin'],
      },
    },
  ],
]);

/** Panel sahte API'leri müşteri adını ve iletişimini buradan okur (g7-06). */
export function findMockUser(id: string): CurrentUser | undefined {
  for (const account of mockAccounts.values()) {
    if (account.user.id === id) return account.user;
  }
  return undefined;
}

function problemResponse(
  status: number,
  payload: {
    type: string;
    title: string;
    detail: string;
    code: string;
    errors?: Record<string, string[]>;
  },
) {
  return HttpResponse.json(
    {
      ...payload,
      status,
      traceId: 'mock-trace-id',
    },
    {
      status,
      headers: {
        'Content-Type': 'application/problem+json',
      },
    },
  );
}

function encodeBase64Utf8(value: string): string {
  const bytes = new TextEncoder().encode(value);
  let binary = '';
  for (const byte of bytes) {
    binary += String.fromCharCode(byte);
  }
  return btoa(binary);
}

function decodeBase64Utf8(encoded: string): string {
  const binary = atob(encoded);
  const bytes = Uint8Array.from(binary, (char) => char.charCodeAt(0));
  return new TextDecoder().decode(bytes);
}

function createAuthResponse(user: CurrentUser): AuthResponse {
  const expiresAtMs = Date.now() + SESSION_DURATION_MS;
  const payload: MockTokenPayload = { user, exp: expiresAtMs };
  const accessToken = `mock.${encodeBase64Utf8(JSON.stringify(payload))}`;

  return {
    accessToken,
    expiresAt: new Date(expiresAtMs).toISOString(),
    user,
  };
}

export function parseMockToken(authHeader: string | null): CurrentUser | null {
  if (!authHeader || !authHeader.startsWith('Bearer ')) {
    return null;
  }

  const token = authHeader.slice('Bearer '.length).trim();
  if (!token.startsWith('mock.')) {
    return null;
  }

  try {
    const raw = decodeBase64Utf8(token.slice('mock.'.length));
    const parsed = JSON.parse(raw) as Partial<MockTokenPayload>;
    if (!parsed.user || typeof parsed.exp !== 'number' || parsed.exp <= Date.now()) {
      return null;
    }
    return parsed.user;
  } catch {
    return null;
  }
}

function validateRegister(body: Partial<RegisterRequest>): Record<string, string[]> {
  const errors: Record<string, string[]> = {};

  const email = body.email?.trim() ?? '';
  if (!email) {
    errors.email = ['E-posta adresi zorunludur.'];
  } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    errors.email = ['Geçerli bir e-posta adresi girin.'];
  }

  const password = body.password ?? '';
  const passwordErrors: string[] = [];
  if (!password) {
    passwordErrors.push('Şifre zorunludur.');
  } else {
    if (password.length < 8) {
      passwordErrors.push('Şifre en az 8 karakter olmalı.');
    }
    if (!/[A-Z]/.test(password)) {
      passwordErrors.push('Şifre en az bir büyük harf içermelidir.');
    }
    if (!/[a-z]/.test(password)) {
      passwordErrors.push('Şifre en az bir küçük harf içermelidir.');
    }
    if (!/[0-9]/.test(password)) {
      passwordErrors.push('Şifre en az bir rakam içermelidir.');
    }
  }
  if (passwordErrors.length > 0) {
    errors.password = passwordErrors;
  }

  const fullName = body.fullName?.trim() ?? '';
  if (!fullName) {
    errors.fullName = ['Ad soyad zorunludur.'];
  } else if (fullName.length > 100) {
    errors.fullName = ['Ad soyad en fazla 100 karakter olabilir.'];
  }

  const phone = body.phone?.trim();
  if (phone && phone.length > 30) {
    errors.phone = ['Telefon numarası en fazla 30 karakter olabilir.'];
  }

  return errors;
}

export const authHandlers = [
  http.post('*/api/auth/login', async ({ request }) => {
    const body = (await request.json().catch(() => ({}))) as Partial<LoginRequest>;
    const email = body.email?.trim().toLowerCase() ?? '';
    const password = body.password ?? '';

    const errors: Record<string, string[]> = {};
    if (!email) {
      errors.email = ['E-posta adresi zorunludur.'];
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      errors.email = ['Geçerli bir e-posta adresi girin.'];
    }
    if (!password) {
      errors.password = ['Şifre zorunludur.'];
    }

    if (Object.keys(errors).length > 0) {
      return problemResponse(400, {
        type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
        title: 'Doğrulama hatası',
        detail: 'Gönderilen bilgilerde hata var.',
        code: 'Common.Validation',
        errors,
      });
    }

    const account = mockAccounts.get(email);
    if (!account || account.password !== password) {
      return problemResponse(401, {
        type: 'https://tools.ietf.org/html/rfc9110#section-15.5.2',
        title: 'Giriş gerekli',
        detail: 'E-posta veya şifre hatalı.',
        code: 'Identity.InvalidCredentials',
      });
    }

    return HttpResponse.json(createAuthResponse(account.user), { status: 200 });
  }),

  http.post('*/api/auth/register', async ({ request }) => {
    const body = (await request.json().catch(() => ({}))) as Partial<RegisterRequest>;
    const errors = validateRegister(body);

    if (Object.keys(errors).length > 0) {
      return problemResponse(400, {
        type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
        title: 'Doğrulama hatası',
        detail: 'Gönderilen bilgilerde hata var.',
        code: 'Common.Validation',
        errors,
      });
    }

    const email = body.email!.trim().toLowerCase();
    if (mockAccounts.has(email)) {
      return problemResponse(409, {
        type: 'https://tools.ietf.org/html/rfc9110#section-15.5.10',
        title: 'Çakışma',
        detail: 'Bu e-posta adresi zaten kayıtlı.',
        code: 'Identity.EmailAlreadyExists',
      });
    }

    const newUser: CurrentUser = {
      id: crypto.randomUUID(),
      email,
      fullName: body.fullName!.trim(),
      ...(body.phone?.trim() ? { phone: body.phone.trim() } : {}),
      roles: ['Customer'],
    };

    mockAccounts.set(email, {
      password: body.password!,
      user: newUser,
    });

    return HttpResponse.json(createAuthResponse(newUser), { status: 201 });
  }),

  http.get('*/api/auth/me', ({ request }) => {
    const user = parseMockToken(request.headers.get('Authorization'));
    if (!user) {
      return problemResponse(401, {
        type: 'https://tools.ietf.org/html/rfc9110#section-15.5.2',
        title: 'Giriş gerekli',
        detail: 'Oturumunuz geçersiz. Lütfen tekrar giriş yapın.',
        code: 'Identity.InvalidSession',
      });
    }

    return HttpResponse.json(user, { status: 200 });
  }),
];
