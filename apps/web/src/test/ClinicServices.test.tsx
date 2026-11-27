import { beforeEach, afterEach, expect, it, vi } from 'vitest';
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import ServicesSection, { ServicesMarquee } from '../modules/public/ServicesSection';
import type { PublicClinicService } from '../modules/clinicServices';

vi.mock('../services/api', () => ({ apiUrl: (path: string) => path }));
const item: PublicClinicService = { id: 'one', name: 'Atención de prueba', shortDescription: 'Descripción breve', visualVariant: 'TEAL' };
let rows: PublicClinicService[], reduced: boolean, frames: Map<number, FrameRequestCallback>, next: number;
beforeEach(() => {
  rows = [{ ...item }]; reduced = false; frames = new Map(); next = 0;
  vi.stubGlobal('fetch', vi.fn(async () => ({ ok: true, json: async () => rows })));
  vi.stubGlobal('ResizeObserver', class { observe() {} disconnect() {} });
  vi.stubGlobal('requestAnimationFrame', (fn: FrameRequestCallback) => { frames.set(++next, fn); return next; });
  vi.stubGlobal('cancelAnimationFrame', (id: number) => frames.delete(id));
  window.matchMedia = vi.fn(() => ({ matches: reduced, addEventListener() {}, removeEventListener() {} }) as unknown as MediaQueryList);
  vi.spyOn(HTMLElement.prototype, 'getBoundingClientRect').mockReturnValue({ width: 700 } as DOMRect);
  HTMLElement.prototype.setPointerCapture = vi.fn();
  vi.stubGlobal('PointerEvent', class extends MouseEvent { pointerId = 1; isPrimary = true; });
});
afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });
function tick(time: number) { act(() => { const callbacks = [...frames.values()]; frames.clear(); callbacks.forEach(fn => fn(time)); }); }
it('loads public services once and hides an empty section', async () => {
  rows = []; const { container } = render(<ServicesSection />); await waitFor(() => expect(fetch).toHaveBeenCalledTimes(1)); expect(container.innerHTML).toBe('');
});
it('renders dynamic services and hides duplicated accessible content', async () => {
  render(<ServicesSection />); expect(await screen.findByRole('heading', { name: item.name })).toBeTruthy();
  expect(screen.getAllByRole('heading', { name: item.name })).toHaveLength(1);
});
it('moves continuously left and can pause and resume', async () => {
  const { container } = render(<ServicesMarquee services={[item]} />); const track = container.querySelector('.services-track') as HTMLElement;
  tick(100); const first = track.style.transform; tick(116); expect(track.style.transform).not.toBe(first);
  await userEvent.click(screen.getByText('Pausar movimiento')); const stopped = track.style.transform; tick(132); expect(track.style.transform).toBe(stopped);
  await userEvent.click(screen.getByText('Reanudar movimiento')); expect(frames.size).toBe(1);
});
it('pauses while dragging and retains the last meaningful direction', () => {
  const { container } = render(<ServicesMarquee services={[item]} />); const track = container.querySelector('.services-track') as HTMLElement, view = screen.getByRole('region');
  const x = () => Number(track.style.transform.match(/\((-?[\d.]+)/)?.[1]);
  fireEvent.pointerDown(view, { clientX: 100, button: 0 }); fireEvent.pointerMove(view, { clientX: 150 }); const dragged = x();
  tick(100); tick(116); expect(x()).toBe(dragged); fireEvent.pointerUp(view); tick(132); expect(x()).toBeGreaterThan(dragged);
  fireEvent.pointerDown(view, { clientX: 150, button: 0 }); fireEvent.pointerMove(view, { clientX: 130 }); fireEvent.pointerUp(view);
  const left = x(); tick(148); expect(x()).toBeLessThan(left);
});
it('ignores tiny direction changes and supports pointer cancellation', () => {
  const { container } = render(<ServicesMarquee services={[item]} />); const view = screen.getByRole('region');
  fireEvent.pointerDown(view, { clientX: 100, button: 0 }); fireEvent.pointerMove(view, { clientX: 103 }); fireEvent.pointerCancel(view);
  const track = container.querySelector('.services-track') as HTMLElement; tick(100); const before = track.style.transform; tick(116); expect(track.style.transform).not.toBe(before);
});
it('reduced motion disables autoplay but preserves keyboard exploration', () => {
  reduced = true; const { container } = render(<ServicesMarquee services={[item]} />); expect(frames.size).toBe(0);
  const track = container.querySelector('.services-track') as HTMLElement; const before = track.style.transform;
  fireEvent.keyDown(screen.getByRole('region'), { key: 'ArrowRight' }); expect(track.style.transform).not.toBe(before);
});
it('many services retain API order and accessible numbering is not repeated', () => {
  const list = Array.from({ length: 10 }, (_, i) => ({ ...item, id: String(i), name: `Servicio ${i}` }));
  render(<ServicesMarquee services={list} />); expect(screen.getAllByRole('heading').map(x => x.textContent)).toEqual(list.map(x => x.name));
});

it('renders real specialty descriptions and omits missing descriptions without placeholder text', () => {
  const list = [item, { ...item, id: 'missing', name: 'Without description', shortDescription: null }, { ...item, id: 'empty', name: 'Empty description', shortDescription: '' }, { ...item, id: 'blank', name: 'Solo espacios', shortDescription: '  ' }];
  render(<ServicesMarquee services={list} />);
  const cards = screen.getAllByRole('article');
  expect(cards).toHaveLength(4);
  expect(cards[0].querySelector('p')?.textContent).toBe(item.shortDescription);
  cards.slice(1).forEach(card => expect(card.querySelector('p')).toBeNull());
  expect(screen.getAllByRole('heading').map(x => x.textContent)).toEqual(list.map(x => x.name));
});
