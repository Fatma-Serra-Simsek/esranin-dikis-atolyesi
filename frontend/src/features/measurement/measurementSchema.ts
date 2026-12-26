import { z } from 'zod';
import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';
import {
  CONDITIONAL_MEASUREMENTS,
  MEASUREMENTS,
  TEMPLATE_MEASUREMENTS,
  checkWaistRatios,
  isMeasurementCode,
  rangeMessage,
  type MeasurementCode,
} from './constants';

export type MeasurementFormValues = Record<string, string>;

const NUMBER_PATTERN = /^\d+([.,]\d+)?$/;

/** "72,5" ya da "72.5" → 72.5; boşsa undefined, sayı değilse NaN. */
export function parseCm(raw: string | undefined): number | undefined {
  const value = (raw ?? '').trim();
  if (!value) return undefined;
  if (!NUMBER_PATTERN.test(value)) return Number.NaN;
  return Number.parseFloat(value.replace(',', '.'));
}

/** Seçime göre zorunlu olan ölçü için nedeni döndürür (ör. "Uzun kol seçtiğiniz için gerekli."). */
export function conditionalRule(
  templateCode: TemplateCode,
  code: string,
  optionCodes: Partial<Record<OptionGroup, string>>,
) {
  return CONDITIONAL_MEASUREMENTS[templateCode].find(
    (rule) => rule.measurementCode === code && optionCodes[rule.group] === rule.optionCode,
  );
}

/**
 * Tek bir ölçünün kuralı: zorunluluk, sayı biçimi, modelin aralığı ve en fazla bir ondalık basamak.
 * Hata yoksa null döner. Ölçü formu ve 3D ölçü rehberi (g6-14) aynı kuralı kullanır.
 */
export function validateMeasurement(
  templateCode: TemplateCode,
  code: string,
  raw: string,
  condition?: { message: string },
): string | null {
  const name = isMeasurementCode(code) ? MEASUREMENTS[code].name : code;
  const rule = isMeasurementCode(code) ? TEMPLATE_MEASUREMENTS[templateCode][code] : undefined;
  const value = parseCm(raw);
  if (value === undefined) {
    if (condition) return condition.message;
    return rule?.required ? `${name} boş kalamaz. Ölçüyü santimetre olarak yazın.` : null;
  }
  if (Number.isNaN(value)) return 'Yalnızca sayı yazın, örneğin 90 ya da 90,5.';
  if (rule && (value < rule.min || value > rule.max)) {
    return rangeMessage(code as MeasurementCode, rule);
  }
  if (Math.round(value * 10) !== value * 10) {
    return `${name} en fazla bir ondalık basamakla yazılmalı (ör. 72,5).`;
  }
  return null;
}

/**
 * Ölçü formu doğrulaması (React Hook Form + Zod). Kurallar sunucudakiyle aynıdır: zorunlu ve
 * koşullu zorunlu ölçü, en fazla bir ondalık basamak, modelin aralığı ve oran kuralları.
 */
export function buildMeasurementSchema(
  templateCode: TemplateCode,
  codes: string[],
  optionCodes: Partial<Record<OptionGroup, string>>,
) {
  return z.record(z.string(), z.string()).superRefine((values, context) => {
    const parsed: Record<string, number> = {};
    for (const code of codes) {
      const raw = values[code] ?? '';
      const message = validateMeasurement(
        templateCode,
        code,
        raw,
        conditionalRule(templateCode, code, optionCodes),
      );
      if (message) {
        context.addIssue({ code: 'custom', path: [code], message });
        continue;
      }
      const value = parseCm(raw);
      if (value !== undefined) parsed[code] = value;
    }
    if (codes.includes('waist') && parsed.waist !== undefined) {
      const ratio = checkWaistRatios(parsed);
      if (ratio) context.addIssue({ code: 'custom', path: ['waist'], message: ratio });
    }
  });
}
