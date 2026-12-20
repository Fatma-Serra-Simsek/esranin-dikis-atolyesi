import { env } from './env';

// Sunucudaki görseller aynı adla güncellendiğinde tarayıcı önbelleği eskisini göstermesin diye
// /uploads adreslerine sürüm eklenir. Görseller yeniden değişirse bu değeri artırın.
const UPLOADS_VERSION = '2026-12-20';

export function assetUrl(url: string | null | undefined): string {
  if (!url) return '';
  if (/^(https?:|data:|blob:)/i.test(url)) return url;
  const base = env.apiBaseUrl.replace(/\/+$/, '');
  const path = url.startsWith('/') ? url : `/${url}`;
  const versioned =
    path.startsWith('/uploads/') && !path.includes('?') ? `${path}?v=${UPLOADS_VERSION}` : path;
  return `${base}${versioned}`;
}
