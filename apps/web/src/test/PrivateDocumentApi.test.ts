import { afterEach, expect, it, vi } from 'vitest';
import { api, setSession } from '../services/api';

afterEach(() => { vi.unstubAllGlobals(); setSession(null); });

it('passes cancellation to private PDF requests without changing authentication', async () => {
  setSession({ accessToken: 'synthetic', expiresAt: '2099-01-01', user: { id: 'test', firstName: 'Test', lastName: '', email: '', roles: [], permissions: [] } });
  const fetcher = vi.fn().mockResolvedValue(new Response(new Blob(['%PDF-test'], { type: 'application/pdf' })));
  vi.stubGlobal('fetch', fetcher);
  const controller = new AbortController();
  const blob = await api<Blob>('/synthetic-document', 'GET', undefined, 'blob', controller.signal);
  expect(await new Promise<string>((resolve, reject) => {
    const reader = new FileReader(); reader.onload = () => resolve(String(reader.result));
    reader.onerror = reject; reader.readAsText(blob);
  })).toBe('%PDF-test');
  expect(fetcher.mock.calls[0][1].signal).toBe(controller.signal);
  expect(fetcher.mock.calls[0][1].headers.Authorization).toBe('Bearer synthetic');
});

it('does not refresh or retry a canceled private document request', async () => {
  const controller = new AbortController();
  const fetcher = vi.fn().mockImplementation(async () => {
    controller.abort(); return new Response('{}', { status: 401 });
  });
  vi.stubGlobal('fetch', fetcher);
  await expect(api('/synthetic-document', 'GET', undefined, 'blob', controller.signal)).rejects.toMatchObject({ name: 'AbortError' });
  expect(fetcher).toHaveBeenCalledTimes(1);
});
