import { expect, it } from 'vitest';
import { archSum, boltonRatio, lowerTeeth, upperTeeth } from '../modules/doctor/orthodontics/dental/types';

const widths = [...upperTeeth.map(fdiCode => ({ fdiCode, widthMm: 10 })),
  ...lowerTeeth.map(fdiCode => ({ fdiCode, widthMm: 8 }))];

it('calculates Bolton from all corresponding lower and upper measurements', () => {
  expect(archSum(widths, 'UPPER')).toBe(120);
  expect(archSum(widths, 'LOWER')).toBe(96);
  expect(archSum(widths, 'UPPER', true)).toBe(60);
  expect(boltonRatio(widths, true)).toBe(80);
  expect(boltonRatio(widths, false)).toBe(80);
});

it('does not invent a total ratio from an incomplete arch', () => {
  const partial = widths.filter(value => value.fdiCode !== 16);
  expect(archSum(partial, 'UPPER')).toBeNull();
  expect(boltonRatio(partial, false)).toBeNull();
  expect(boltonRatio(partial, true)).toBe(80);
});

it('does not calculate anterior Bolton when any anterior width is absent', () => {
  expect(boltonRatio(widths.filter(value => value.fdiCode !== 31), true)).toBeNull();
});

it.each([0, -1, Number.NaN, Number.POSITIVE_INFINITY])('rejects unusable widths in calculated totals: %s', widthMm => {
  expect(archSum(widths.map(value => value.fdiCode === 16 ? { ...value, widthMm } : value), 'UPPER')).toBeNull();
});
