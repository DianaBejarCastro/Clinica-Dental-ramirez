import { clinicalRequestHeaders, setClinicalWriteScope } from './clinicalWriteScope';
export interface CurrentUser { id: string; firstName: string; lastName: string; email: string; roles: string[]; permissions: string[]; requiresProfileCompletion?: boolean }
export interface Session { accessToken: string; expiresAt: string; user: CurrentUser }
export interface Role { id: string; code: string; name: string; description: string | null; isActive: boolean; isSystem: boolean; permissionIds: string[] }
export interface Permission { id: string; code: string; name: string; module: string }
export interface User { id: string; firstName: string; lastName: string; email: string | null; phone: string | null; documentNumber?: string | null; documentType?: string | null; documentCountryCode?: string | null; birthDate?: string | null; gender?: string | null; address?: string | null; canLogin?: boolean; hasDoctorProfile?: boolean; hasPatientProfile?: boolean; hasDentalAssistantProfile?: boolean; isActive: boolean; roles: { id: string; code?: string; name: string }[] }
const base = import.meta.env.VITE_API_BASE_URL || import.meta.env.VITE_API_URL || 'http://localhost:5000';
export const apiUrl = (path: string) => base + path;
let session: Session | null = null;
let refreshing: Promise<Session> | null = null;
const listeners = new Set<() => void>();
export const getSession = () => session;
export const subscribe = (listener: () => void) => { listeners.add(listener); return () => { listeners.delete(listener); }; };
export function setSession(value: Session | null) { if (!value || session?.user.id !== value.user.id) setClinicalWriteScope(null); session = value; listeners.forEach(fn => fn()); }
export class ApiError extends Error { constructor(public status: number, message: string, public details?: unknown) { super(message); } }
function problemMessage(problem: unknown, status: number): string {
  if (problem && typeof problem === 'object') {
    const value = problem as Record<string, unknown>;
    if (value.errors && typeof value.errors === 'object') {
      const messages = Object.values(value.errors).flatMap(errors => Array.isArray(errors) ? errors : [errors])
        .filter((message): message is string => typeof message === 'string' && !!message.trim());
      if (messages.length) return [...new Set(messages)].join(' ');
    }
    if (typeof value.title === 'string' && value.title.trim()) return value.title;
    if (typeof value.message === 'string' && value.message.trim()) return value.message;
  }
  return status === 403 ? 'No tienes permiso para esta acción.' : 'No se pudo completar la solicitud.';
}
async function send<T>(path: string, method = 'GET', data?: unknown, responseType: 'json' | 'blob' = 'json', signal?: AbortSignal, clinicalHeaders: Record<string, string> = {}): Promise<T> {
  const response = await fetch(base + path, { method, signal, credentials: 'include', headers: {
    ...(data instanceof FormData ? {} : { 'Content-Type': 'application/json' }), 'X-Clinic-Request': '1',
    ...(session ? { Authorization: `Bearer ${session.accessToken}` } : {}),
    ...clinicalHeaders,
  }, body: data instanceof FormData ? data : data === undefined ? undefined : JSON.stringify(data) });
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    throw new ApiError(response.status, problemMessage(problem, response.status), problem);
  }
  return response.status === 204 ? undefined as T : responseType === 'blob' ? await response.blob() as T : response.json();
}
export function refresh(): Promise<Session> {
  if (!refreshing) refreshing = send<Session>('/api/auth/refresh', 'POST')
    .then(value => { setSession(value); return value; })
    .catch(error => { setSession(null); throw error; }).finally(() => { refreshing = null; });
  return refreshing;
}
export async function login(email: string, password: string) { const value = await send<Session>('/api/auth/login', 'POST', { email, password }); setSession(value); }
export async function logout() {
  if (refreshing) await refreshing.catch(() => undefined);
  await send('/api/auth/logout', 'POST');
  setSession(null);
}
export async function api<T>(path: string, method = 'GET', data?: unknown, responseType: 'json' | 'blob' = 'json', signal?: AbortSignal): Promise<T> {
  const token = session?.accessToken;
  const clinicalHeaders = clinicalRequestHeaders(path);
  try { return await send<T>(path, method, data, responseType, signal, clinicalHeaders); }
  catch (error) {
    if (!(error instanceof ApiError) || error.status !== 401) throw error;
    signal?.throwIfAborted();
    if (!session || session.accessToken === token) await refresh();
    try { return await send<T>(path, method, data, responseType, signal, clinicalHeaders); }
    catch (retryError) { if (retryError instanceof ApiError && retryError.status === 401) setSession(null); throw retryError; }
  }
}

export const googleChallenge = () => send<{ nonce: string }>("/api/auth/google/challenge", "POST");
export async function googleLogin(credential: string) { const value = await send<Session>("/api/auth/google", "POST", { credential }); setSession(value); return value; }
