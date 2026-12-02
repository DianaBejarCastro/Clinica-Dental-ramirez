import { useCallback, useEffect, useRef, useState } from 'react';
import { ApiError } from '../../../../services/api';
import { flushClinicalDrafts, setClinicalWriteScope } from '../../../../services/clinicalWriteScope';
import { patientConsultationApi, type PatientConsultationSession, type StartConsultationInput, type TreatmentSelection } from './api';

export function consultationMessage(error: unknown) {
  if (error instanceof ApiError) {
    if (error.status === 409) return 'La consulta cambió desde otra sesión. Actualiza la consulta antes de continuar; tus datos no se han descartado.';
    if (error.status === 403) return 'No tienes autorización para realizar esta operación en la consulta.';
    if (error.status === 404 || error.status === 405) return 'El servicio de consultas todavía no está disponible. Solicita actualizar la API y aplicar su migración.';
  }
  return error instanceof Error && error.message.startsWith('Guarda ') ? error.message : 'No se pudo guardar la consulta. Tus datos se conservan; vuelve a intentarlo.';
}
export default function usePatientConsultation(patientId: string | undefined, enabled: boolean, onCompleted: () => void) {
  const [session, setSession] = useState<PatientConsultationSession | null>(null), [loading, setLoading] = useState(false), [busy, setBusy] = useState(false), [error, setError] = useState(''), [refresh, setRefresh] = useState(0);
  const sessionRef = useRef<PatientConsultationSession | null>(null);
  const identity = useRef(patientId), mounted = useRef(true), locked = useRef(false), completed = useRef(onCompleted); identity.current = patientId; completed.current = onCompleted;
  useEffect(() => { mounted.current = true; return () => { mounted.current = false; setClinicalWriteScope(null); }; }, []);
  const adopt = useCallback((next: PatientConsultationSession | null) => {
    if (next && next.patientId !== identity.current) return;
    const open = next?.status === 'OPEN' ? next : null;
    setClinicalWriteScope(open?.activeEncounterId ? { patientId: open.patientId, consultationId: open.id, encounterId: open.activeEncounterId, revision: open.revision } : null);
    sessionRef.current = open; setSession(open);
  }, []);
  useEffect(() => {
    const controller = new AbortController(); sessionRef.current = null; setSession(null); setClinicalWriteScope(null); setError(''); setLoading(!!patientId && enabled);
    if (patientId && enabled) void patientConsultationApi.active(patientId, controller.signal).then(next => { if (!controller.signal.aborted) adopt(next); }).catch(reason => { if (!controller.signal.aborted) setError(consultationMessage(reason)); }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => { controller.abort(); setClinicalWriteScope(null); };
  }, [patientId, enabled, refresh, adopt]);
  async function execute(work: (current: PatientConsultationSession | null) => Promise<PatientConsultationSession>, flush = false) {
    if (!patientId || locked.current) return null;
    const requestedPatient = patientId; locked.current = true; setBusy(true); setError('');
    try {
      if (flush) await flushClinicalDrafts();
      const next = await work(sessionRef.current);
      if (mounted.current && identity.current === requestedPatient) { adopt(next); if (next.status === 'COMPLETED') completed.current(); return next; }
      return null;
    } catch (reason) { if (mounted.current && identity.current === requestedPatient) setError(consultationMessage(reason)); return null; }
    finally { locked.current = false; if (mounted.current && identity.current === requestedPatient) setBusy(false); }
  }
  return {
    session: session?.patientId === patientId ? session : null, loading, busy, error, setError, adopt,
    reload: () => { void flushClinicalDrafts().then(() => setRefresh(value => value + 1)).catch(reason => setError(consultationMessage(reason))); },
    start: (input: StartConsultationInput) => execute(() => patientConsultationApi.start(patientId!, input)),
    add: (input: TreatmentSelection) => session ? execute(current => { if (!current) throw new Error('No active consultation'); return patientConsultationApi.add(patientId!, current.id, { ...input, expectedRevision: current.revision }); }, true) : Promise.resolve(null),
    select: (encounterId: string) => session && encounterId !== session.activeEncounterId ? execute(current => { if (!current) throw new Error('No active consultation'); return patientConsultationApi.select(patientId!, current.id, encounterId, current.revision); }, true) : Promise.resolve(session),
    complete: () => session ? execute(current => { if (!current) throw new Error('No active consultation'); return patientConsultationApi.complete(patientId!, current.id, current.revision); }, true) : Promise.resolve(null),
  };
}
