import { render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import L from 'leaflet';
beforeEach(() => { vi.spyOn(L.Map.prototype, 'fitBounds'); vi.spyOn(L.Map.prototype, 'setView'); });
import BranchesSection from '../modules/public/BranchesSection';
const branch = { id: 'a', name: 'Central', address: 'Calle principal', city: 'Llallagua', department: 'Potosí', phone: '12345', latitude: -18.42, longitude: -66.58 };
afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });
it('loads one list, renders multiple markers and fits bounds', async () => {
  const fetch = vi.fn().mockResolvedValue(Response.json([branch, { ...branch, id: 'b', name: 'Norte', latitude: -17 }]));
  vi.stubGlobal('fetch', fetch); 
  render(<BranchesSection />); await screen.findByText('Central');
  await waitFor(() => expect(document.querySelectorAll('.leaflet-marker-icon')).toHaveLength(2));
  expect(L.Map.prototype.fitBounds).toHaveBeenCalled(); expect(fetch).toHaveBeenCalledTimes(1);
  const link = screen.getByRole('link', { name: /Cómo llegar a Central/ });
  expect(link.getAttribute('href')).toContain('-18.42,-66.58');
  expect(link.getAttribute('rel')).toBe('noopener noreferrer');
  expect(document.querySelectorAll('.leaflet-container')).toHaveLength(1);
});
it('centers a single branch on its persisted coordinates', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json([branch])));
  render(<BranchesSection />); await screen.findByText('Central');
  await waitFor(() => expect(L.Map.prototype.setView).toHaveBeenCalledWith([-18.42, -66.58], 15));
  expect(document.querySelector('.leaflet-marker-icon')?.getAttribute('title')).toBe('Central');
});
it('keeps address without inventing coordinates or directions', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json([{ ...branch, latitude: null, longitude: null }])));
  render(<BranchesSection />); await screen.findByText('Central');
  expect(screen.queryByRole('region', { name: 'Mapa de nuestras sucursales' })).toBeNull();
  expect(screen.queryByRole('link', { name: /Cómo llegar/ })).toBeNull();
});

it('renders OpenStreetMap tiles and directions without Google Maps configuration', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json([branch])));
  render(<BranchesSection />); await screen.findByRole('region', { name: 'Mapa de nuestras sucursales' });
  expect(document.querySelector('.leaflet-tile')?.getAttribute('src')).toContain('tile.openstreetmap.org');
  expect(screen.getByText('Central')).toBeTruthy();
  expect(screen.getByRole('link', { name: /Cómo llegar/ })).toBeTruthy();
});
it('uses homepage-provided branches without fetching them again', () => {
  const fetch = vi.fn();
  vi.stubGlobal('fetch', fetch);
  render(<BranchesSection branches={[{ ...branch, latitude: null, longitude: null }]} />);
  expect(screen.getByText('Central')).toBeTruthy();
  expect(fetch).not.toHaveBeenCalled();
});
