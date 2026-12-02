import { afterEach, expect, it, vi } from 'vitest';
import { api, setSession } from '../services/api';
import { clinicalRequestHeaders, flushClinicalDrafts, registerClinicalDraft, setClinicalWriteScope } from '../services/clinicalWriteScope';

afterEach(() => { setClinicalWriteScope(null); setSession(null); vi.unstubAllGlobals(); });
const scope = (encounterId:string) => ({patientId:'patient',consultationId:'consultation',encounterId,revision:1});
it('keeps the original treatment on an authentication retry even if selection changes', async () => {
  const user={id:'doctor',firstName:'Doctor',lastName:'Prueba',email:'doctor@example.test',roles:['DOCTOR'],permissions:[]};
  setSession({accessToken:'old',expiresAt:'2099-01-01',user}); setClinicalWriteScope(scope('treatment-a'));
  const headers:Record<string,string>[]=[]; let calls=0;
  vi.stubGlobal('fetch', vi.fn(async (url:string,options:RequestInit) => {
    if(url.endsWith('/api/auth/refresh')) {setClinicalWriteScope(scope('treatment-b'));return Response.json({accessToken:'new',expiresAt:'2099-01-01',user});}
    headers.push(options.headers as Record<string,string>);
    return ++calls===1?Response.json({title:'Expired'},{status:401}):Response.json({saved:true});
  }));
  await api('/api/doctor/patients/patient/odontogram-teeth','PUT',{});
  expect(headers.map(header=>header['X-Active-Encounter-Id'])).toEqual(['treatment-a','treatment-a']);
  expect(clinicalRequestHeaders('/api/doctor/patients/patient')['X-Active-Encounter-Id']).toBe('treatment-b');
});
it('blocks context changes when a draft cannot be saved and unregisters safely', async () => {
  const remove=registerClinicalDraft({key:'scope-test',isDirty:()=>true,save:async()=>{throw new Error('Guarda los cambios');}});
  await expect(flushClinicalDrafts()).rejects.toThrow('Guarda los cambios'); remove();
  await expect(flushClinicalDrafts()).resolves.toBeUndefined();
});
it('clears clinical context on logout or when switching user', () => {
  setClinicalWriteScope(scope('treatment-a'));setSession(null);
  expect(clinicalRequestHeaders('/api/doctor/patients/patient')).toEqual({});
});
