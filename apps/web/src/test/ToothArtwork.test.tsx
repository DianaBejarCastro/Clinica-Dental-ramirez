import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { OdontogramChart, universalNumber } from '../modules/doctor/odontogram/OdontogramChart';
import type { Catalogs, Tooth } from '../modules/doctor/odontogram/api';

afterEach(cleanup);
const tooth = (fdiCode: number): Tooth => ({ id:fdiCode, fdiCode, quadrant:Math.floor(fdiCode/10), dentitionClass:fdiCode<50?'PERMANENT':'PRIMARY', toothType:'MOLAR', displayOrder:fdiCode, isActive:true });
it('maps FDI quadrants to universal numbering including primary letters', () => {
  expect([18,11,21,28,38,31,41,48].map(code => universalNumber(tooth(code)))).toEqual(['1','8','9','16','17','24','25','32']);
  expect([55,51,61,65,75,71,81,85].map(code => universalNumber(tooth(code)))).toEqual(['A','E','F','J','K','O','P','T']);
});
it('preserves FDI selection semantics while displaying universal numbers and saved marks', () => {
  const catalogs: Catalogs = { teeth:[tooth(16)], surfaces:[], findings:[{id:1,code:'CROWN_ADAPTED',name:'Corona',category:'RESTORATION',appliesToWholeTooth:true,appliesToSurface:false,displayOrder:1,isActive:true}] };
  const select = vi.fn();
  const {container} = render(<OdontogramChart catalogs={catalogs} mode="PERMANENT" findings={[{dentalToothId:16,findingTypeId:1,surfaceIds:[],observation:null,treatmentStage:'PLANNED'}]} selected={16} surfaces={[]} editable={false} onTooth={select} onSurface={vi.fn()} professional numbering="UNIVERSAL"/>);
  const button=screen.getByRole('button',{name:'Diente 16'});
  expect(button.getAttribute('aria-pressed')).toBe('true');
  expect(button.textContent).toBe('3');
  fireEvent.click(button);
  expect(select).toHaveBeenCalledWith(16);
  expect(container.querySelectorAll('.odo-anatomy')).toHaveLength(2);
  expect(container.querySelector('[stroke="#a247d4"]')).not.toBeNull();
});
