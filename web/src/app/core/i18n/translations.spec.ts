import { AR } from './ar';
import { EN } from './en';

function keys(value: unknown, prefix = ''): string[] {
  if (typeof value !== 'object' || value === null) return [prefix];
  return Object.entries(value).flatMap(([k, v]) => keys(v, prefix ? `${prefix}.${k}` : k));
}

describe('translations', () => {
  it('Arabic has every English key and no others', () => {
    expect(keys(AR).sort()).toEqual(keys(EN).sort());
  });

  it('no Arabic text is left empty or in English by mistake', () => {
    const englishOnly = keys(AR).filter((key) => {
      const value = key.split('.').reduce<unknown>((o, k) => (o as Record<string, unknown>)[k], AR) as string;
      return value.trim() === '' || (/^[A-Za-z][A-Za-z .,'’!?]+$/.test(value) && !/SmartProcure/.test(value));
    });
    expect(englishOnly).toEqual([]);
  });
});
