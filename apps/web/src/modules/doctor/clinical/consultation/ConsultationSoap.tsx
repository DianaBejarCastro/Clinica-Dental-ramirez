import { useEffect, useRef, useState } from 'react';
import { registerClinicalDraft } from '../../../../services/clinicalWriteScope';
import { patientConsultationApi, type PatientConsultationSession } from './api';
import { consultationMessage } from './usePatientConsultation';

const fields = [['subjective', 'S — Subjetivo'], ['objective', 'O — Objetivo'], ['assessment', 'A — Evaluación'], ['plan', 'P — Plan']] as const;
export default function ConsultationSoap({ session, canEdit, onSaved }: { session: PatientConsultationSession; canEdit: boolean; onSaved: (value: PatientConsultationSession) => void }) {
  const note = session.activeSoap;
  const [values, setValues] = useState(() => Object.fromEntries(fields.map(([key]) => [key, note?.[key] ?? ''])) as Record<typeof fields[number][0], string>), [dirty, setDirty] = useState(false), [busy, setBusy] = useState(false), [error, setError] = useState(''), [notice, setNotice] = useState('');
  const live = useRef(true), locked = useRef(false), current = useRef({ session, values, dirty, canEdit }); current.current = { session, values, dirty, canEdit };
  useEffect(() => { live.current = true; return () => { live.current = false; }; }, []);
  async function save(sign = false) {
    const snapshot = current.current; if (!snapshot.dirty && !sign) return;
    if (!snapshot.canEdit || snapshot.session.activeSoap?.status === 'SIGNED') throw new Error('Guarda los cambios desde una nota editable antes de continuar.');
    if (locked.current) throw new Error('Guarda la nota cuando termine la operación actual.');
    if (!snapshot.session.activeEncounterId) throw new Error('Guarda la nota después de seleccionar un tratamiento.');
    locked.current = true; setBusy(true); setError('');
    try { const next = await patientConsultationApi.soap(snapshot.session.patientId, snapshot.session.id, { ...snapshot.values, encounterId: snapshot.session.activeEncounterId, expectedRevision: snapshot.session.revision, revision: snapshot.session.activeSoap?.revision ?? 0, sign }); if (live.current) { current.current = { ...current.current, session: next, dirty: false }; setDirty(false); setNotice(sign ? 'Nota firmada.' : 'Nota guardada.'); onSaved(next); } }
    catch (reason) { const message = consultationMessage(reason); if (live.current) setError(message); throw new Error(`Guarda la nota clínica antes de continuar. ${message}`); }
    finally { locked.current = false; if (live.current) setBusy(false); }
  }
  useEffect(() => registerClinicalDraft({ key: `consultation-soap-${session.id}-${session.activeEncounterId}`, isDirty: () => current.current.dirty, save: () => save(false) }), [session.id, session.activeEncounterId]);
  return <section className="card patient-consultation-soap"><h2>Nota clínica SOAP</h2><p>Tratamiento: {session.treatments.find(treatment => treatment.encounterId === session.activeEncounterId)?.title}</p>{note?.status === 'SIGNED' && <p>Nota firmada; el registro se conserva sin modificaciones.</p>}<fieldset disabled={!canEdit || busy || note?.status === 'SIGNED'}><div className="patient-consultation-fields">{fields.map(([key, label]) => <label key={key}>{label}<textarea value={values[key]} maxLength={8000} rows={5} onChange={event => { setValues(current => ({ ...current, [key]: event.target.value })); setDirty(true); }}/></label>)}</div><div className="patient-consultation-actions"><button type="button" disabled={!dirty || busy} onClick={() => void save(false).catch(() => undefined)}>Guardar nota</button><button type="button" disabled={busy || fields.some(([key]) => !values[key].trim())} onClick={() => { if (window.confirm('¿Deseas firmar esta nota? Una nota firmada no podrá modificarse.')) void save(true).catch(() => undefined); }}>Firmar nota</button></div></fieldset>{error && <p role="alert">{error}</p>}{notice && <p role="status">{notice}</p>}</section>;
}
