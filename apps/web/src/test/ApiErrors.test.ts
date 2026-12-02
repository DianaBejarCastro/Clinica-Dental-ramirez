import { afterEach, expect, it, vi } from 'vitest';
import { api, setSession } from '../services/api';

afterEach(() => { vi.unstubAllGlobals(); setSession(null); });

it('shows field validation errors instead of the generic problem title', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json({
    title: 'One or more validation errors occurred.',
    errors: { Email: ['El correo no es válido.'], Phone: ['El teléfono no es válido.', 'El correo no es válido.'] },
  }, { status: 400 })));
  await expect(api('/synthetic-admission', 'PUT', {})).rejects.toMatchObject({
    status: 400, message: 'El correo no es válido. El teléfono no es válido.',
  });
});

it('preserves specific server errors and their HTTP status', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json({ title: 'La ficha cambió. Recarga antes de guardar.' }, { status: 409 })));
  await expect(api('/synthetic-admission', 'PUT', {})).rejects.toMatchObject({ status: 409, message: 'La ficha cambió. Recarga antes de guardar.' });
});

it.each([null, { title: null, errors: { Invalid: [null, 123] } }])('handles malformed problem responses safely: %s', async problem => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json(problem, { status: 403 })));
  await expect(api('/synthetic-admission', 'PUT', {})).rejects.toMatchObject({ status: 403, message: 'No tienes permiso para esta acción.' });
});

it('keeps the status available for an empty missing-endpoint response', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 404 })));
  await expect(api('/synthetic-admission', 'PUT', {})).rejects.toMatchObject({ status: 404 });
});
