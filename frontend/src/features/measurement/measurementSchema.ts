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
      const name = isMeasurementCode(code) ? MEASUREMENTS[code].name : code;
      const rule = isMeasurementCode(code) ? TEMPLATE_MEASUREMENTS[templateCode][code] : undefined;
      const condition = conditionalRule(templateCode, code, optionCodes);
      const raw = values[code] ?? '';
      const value = parseCm(raw);
      const issue = (message: string) =>
        context.addIssue({ code: 'custom', path: [code], message });

      if (value === undefined) {
        if (condition) issue(condition.message);
        else if (rule?.required) issue(`${name} boş kalamaz. Ölçüyü santimetre olarak yazın.`);
        continue;
      }
      if (Number.isNaN(value)) {
        issue('Yalnızca sayı yazın, örneğin 90 ya da 90,5.');
        continue;
      }
      if (rule && (value < rule.min || value > rule.max)) {
        issue(rangeMessage(code as MeasurementCode, rule));
        continue;
      }
      if (Math.round(value * 10) !== value * 10) {
        issue(`${name} en fazla bir ondalık basamakla yazılmalı (ör. 72,5).`);
        continue;
      }
      parsed[code] = value;
    }
    if (codes.includes('waist') && parsed.waist !== undefined) {
      const ratio = checkWaistRatios(parsed);
      if (ratio) context.addIssue({ code: 'custom', path: ['waist'], message: ratio });
    }
  });
}
