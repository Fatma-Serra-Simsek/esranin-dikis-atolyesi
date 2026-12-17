const TR_FORMATTER = new Intl.NumberFormat('tr-TR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

/**
 * Türkçe para/sayı biçimini ("1.249,90") sayıya çevirir.
 * En fazla iki ondalık kabul eder; geçersizse null döner.
 */
export function parseMoney(raw: string): number | null {
  const cleaned = raw.trim().replace(/\s+/g, '');
  if (!cleaned) {
    return null;
  }

  let normalized: string;

  if (cleaned.includes(',')) {
    const parts = cleaned.split(',');
    if (parts.length !== 2) {
      return null;
    }

    const [integerPart, decimalPart] = parts;
    if (!/^\d{1,2}$/.test(decimalPart)) {
      return null;
    }

    if (!/^\d+$/.test(integerPart) && !/^\d{1,3}(\.\d{3})+$/.test(integerPart)) {
      return null;
    }

    normalized = `${integerPart.replaceAll('.', '')}.${decimalPart}`;
  } else if (cleaned.includes('.')) {
    if (/^\d{1,3}(\.\d{3})+$/.test(cleaned)) {
      normalized = cleaned.replaceAll('.', '');
    } else if (/^\d+\.\d{1,2}$/.test(cleaned)) {
      normalized = cleaned;
    } else {
      return null;
    }
  } else if (/^\d+$/.test(cleaned)) {
    normalized = cleaned;
  } else {
    return null;
  }

  const parsed = Number(normalized);
  if (!Number.isFinite(parsed) || parsed < 0) {
    return null;
  }

  return Math.round(parsed * 100) / 100;
}

export function formatMoneyInput(value: number | string | null | undefined): string {
  if (value === null || value === undefined || value === '') {
    return '';
  }

  const numeric = typeof value === 'number' ? value : parseMoney(value);
  if (numeric === null || !Number.isFinite(numeric)) {
    return typeof value === 'string' ? value : '';
  }

  return TR_FORMATTER.format(numeric);
}
