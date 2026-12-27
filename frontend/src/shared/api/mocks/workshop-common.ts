import { HttpResponse } from 'msw';
import type { CurrentUser } from '../generated/model';
import { parseMockToken } from './authHandlers';

// Esra paneli sahte API'lerinin ortak parçaları (g7-06, g7-07, g7-08). Yalnızca authHandlers'a
// bağlıdır; sepet ve checkout sahte API'leri de içe aktardığı için döngü oluşturmaz.

export function problem(status: number, title: string, detail: string, code?: string) {
  return HttpResponse.json(
    { type: 'about:blank', title, status, detail, code },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

export function validationProblem(errors: Record<string, string[]>) {
  return HttpResponse.json(
    {
      type: 'about:blank',
      title: 'Doğrulama hatası',
      status: 400,
      detail: 'Gönderilen bilgiler geçersiz.',
      errors,
    },
    { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

export function forbidden() {
  return problem(403, 'Yetkisiz erişim', 'Bu işlem için yetkiniz yok.', 'Auth.Forbidden');
}

/** WorkshopOnly politikası: Workshop ya da Admin rolü. Değilse 401 ya da 403 yanıtı döner. */
export function requireWorkshop(request: Request): CurrentUser | Response {
  const user = parseMockToken(request.headers.get('Authorization'));
  if (!user) {
    return problem(401, 'Yetkisiz', 'Bu işlem için giriş yapmalısınız.', 'Auth.Unauthorized');
  }
  if (!user.roles.some((role) => role === 'Workshop' || role === 'Admin')) return forbidden();
  return user;
}

export function isTwoDecimals(value: number): boolean {
  return Math.abs(Math.round(value * 100) - value * 100) < 1e-6;
}
