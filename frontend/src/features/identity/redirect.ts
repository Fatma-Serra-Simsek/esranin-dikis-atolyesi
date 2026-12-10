const AUTH_ROUTES = new Set(['/giris', '/kayit']);

/**
 * Yalnızca uygulama içi göreli yolları kabul eder (açık yönlendirmeyi engeller).
 */
export function sanitizeReturnPath(raw: string | null | undefined, fallback = '/'): string {
  if (!raw) {
    return fallback;
  }

  const trimmed = raw.trim();
  if (!trimmed.startsWith('/') || trimmed.startsWith('//') || trimmed.includes('\\')) {
    return fallback;
  }

  try {
    const parsed = new URL(trimmed, 'http://localhost');
    if (parsed.origin !== 'http://localhost') {
      return fallback;
    }
    if (AUTH_ROUTES.has(parsed.pathname)) {
      return fallback;
    }
    return `${parsed.pathname}${parsed.search}${parsed.hash}`;
  } catch {
    return fallback;
  }
}

export function buildLoginUrl(pathname: string, search = ''): string {
  const target = `${pathname}${search}`;
  const safeTarget = sanitizeReturnPath(target, '');
  if (!safeTarget || safeTarget === '/') {
    return '/giris';
  }
  return `/giris?donus=${encodeURIComponent(safeTarget)}`;
}
