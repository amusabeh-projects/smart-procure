import { en } from './shared/i18n/en';
import { ar } from './shared/i18n/ar';

describe('Translations', () => {
  it('has every English key in Arabic and the reverse', () => {
    const enKeys = Object.keys(en).sort();
    const arKeys = Object.keys(ar).sort();
    expect(arKeys).toEqual(enKeys);
  });

  it('has no empty texts', () => {
    expect(Object.values(en).every(v => v.trim().length > 0)).toBe(true);
    expect(Object.values(ar).every(v => v.trim().length > 0)).toBe(true);
  });
});
