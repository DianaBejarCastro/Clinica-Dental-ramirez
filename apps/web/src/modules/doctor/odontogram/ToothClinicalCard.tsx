import { useEffect, useRef, useState } from 'react';
import { ApiError } from '../../../services/api';
import type { Catalogs, Dentition, Detail, Finding, Tooth } from './api';
import ToothFindingsPanel from './ToothFindingsPanel';
import { ToothIllustration } from './OdontogramChart';
import { toothClinicalApi, type ToothClinicalContext, type ToothHistoryPage } from './toothClinicalApi';

const localDate = (value: string) => new Date(value).toLocaleString('es-BO', { timeZone: 'America/La_Paz', dateStyle: 'short', timeStyle: 'short' });
function errorText(error: unknown) {
  if (error instanceof ApiError) {
    if (error.status === 409) return 'El odontograma cambió en otra sesión. Tus datos se conservan; vuelve a consultar la versión actual antes de guardar.';
    if (error.status === 403) return 'No tienes permiso para registrar o consultar esta pieza.';
    if (error.status === 404 || error.status === 405) return 'El servicio de historia dental no está disponible. Solicita actualizar la API y su migración.';
    if (error.status < 500 && error.message !== 'No se pudo completar la solicitud.') return error.message;
  }
  return 'No se pudo completar la operación. Tus datos se conservan; vuelve a intentarlo.';
}

export default function ToothClinicalCard({ patientId, tooth, catalogs, detail, canEdit, mode, onSaved, surfaces, onSurfaces, onRegistrationChange }: {
  patientId: string; tooth: Tooth | null; catalogs: Catalogs; detail: Detail | null; canEdit: boolean;
  mode: Dentition; onSaved: (detail: Detail) => void;
  surfaces: number[]; onSurfaces: (ids: number[]) => void; onRegistrationChange: (editable: boolean) => void;
}) {
  const [view, setView] = useState<'actions' | 'register' | 'history'>('actions');
  const [context, setContext] = useState<ToothClinicalContext | null>(null);
  const [findings, setFindings] = useState<Finding[]>([]);
  const [editIndex, setEditIndex] = useState<number | null>(null);
  const [pendingFinding, setPendingFinding] = useState(false);
  const mounted = useRef(true);
  useEffect(() => { mounted.current = true; return () => { mounted.current = false; }; }, []);
  const [error, setError] = useState(''), [notice, setNotice] = useState(''), [busy, setBusy] = useState(false);
  const [from, setFrom] = useState(''), [to, setTo] = useState('');
  const [filter, setFilter] = useState({ from: '', to: '', page: 1 });
  const [history, setHistory] = useState<ToothHistoryPage | null>(null);
  const saving = useRef(false), selection = useRef(''); selection.current = `${patientId}:${tooth?.id}`;
  useEffect(() => {
    setView('actions'); setContext(null); setFindings([]); onSurfaces([]); setEditIndex(null);
    setError(''); setNotice(''); setHistory(null); setFrom(''); setTo(''); setFilter({ from: '', to: '', page: 1 });
  }, [patientId, tooth?.id]);
  useEffect(() => {
    if (!tooth || view === 'actions') return;
    if (view === 'register' && context) { setBusy(false); return; }
    const controller = new AbortController(); setBusy(true); setError('');
    if (view === 'register') {
      void toothClinicalApi.get(patientId, tooth.id, controller.signal).then(value => {
        if (controller.signal.aborted) return;
        setContext(value); setFindings(value.detail?.findings.filter(f => f.dentalToothId === tooth.id).map(f => ({ ...f, surfaceIds: [...f.surfaceIds] })) ?? []);
      }).catch(reason => { if (!controller.signal.aborted) setError(errorText(reason)); }).finally(() => { if (!controller.signal.aborted) setBusy(false); });
    } else {
      void toothClinicalApi.history(patientId, tooth.id, filter.from, filter.to, filter.page, controller.signal).then(value => { if (!controller.signal.aborted) setHistory(value); })
        .catch(reason => { if (!controller.signal.aborted) setError(errorText(reason)); }).finally(() => { if (!controller.signal.aborted) setBusy(false); });
    }
    return () => controller.abort();
  }, [patientId, tooth?.id, view, filter]);
  useEffect(() => { onRegistrationChange(view === 'register' && canEdit && !!context?.canRecord && !busy); }, [view, canEdit, context?.canRecord, busy, onRegistrationChange]);
  const typeName = (finding: Finding) => catalogs.findings.find(t => t.id === finding.findingTypeId)?.name ?? 'Hallazgo registrado';
  const zones = (finding: Finding) => finding.surfaceIds.length ? finding.surfaceIds.map(id => catalogs.surfaces.find(s => s.id === id)?.name ?? 'Superficie registrada').join(', ') : 'Pieza completa';
  async function save() {
    if (!tooth || !canEdit || !context?.canRecord || saving.current) return;
    if (pendingFinding) { setError('Agrega el hallazgo o aplica su edición antes de guardar los cambios de la pieza.'); return; }
    const key = selection.current; saving.current = true; setBusy(true); setError(''); setNotice('');
    try {
      const next = await toothClinicalApi.save(patientId, tooth.id, {
        expectedExamId: context.detail?.exam.id ?? null, expectedRevision: context.detail?.exam.revision ?? null,
        dentitionMode: context.detail && context.detail.exam.dentitionMode !== 'MIXED' && context.detail.exam.dentitionMode !== tooth.dentitionClass ? 'MIXED' : context.detail?.exam.dentitionMode ?? mode,
        findings: findings.map(({ findingTypeId, surfaceIds, observation, treatmentStage, material, clinicalStatus }) => ({ findingTypeId, surfaceIds, observation, treatmentStage, material, clinicalStatus })),
      });
      if (mounted.current && selection.current === key) { onSaved(next); setContext({ ...context, detail: next }); setNotice('Cambios guardados con fecha y odontólogo responsable.'); setView('actions'); }
    } catch (reason) { if (mounted.current && selection.current === key) setError(errorText(reason)); }
    finally { saving.current = false; if (mounted.current && selection.current === key) setBusy(false); }
  }
  const savedFindings = detail?.findings.filter(f => f.dentalToothId === tooth?.id) ?? [];
  const writable = canEdit && !!context?.canRecord && !busy;
  return <aside className="odo-tooth-clinical-card" aria-labelledby="odo-tooth-history-title">
    <h2 id="odo-tooth-history-title"><span aria-hidden="true">▣</span> Historial de cambios odontológicos</h2>
    {tooth && <div className="odo-tooth-card-content">
      <p className="odo-selected-piece"><strong>Pieza {tooth.fdiCode}</strong><span>{tooth.dentitionClass === 'PRIMARY' ? 'Dentición temporal' : 'Dentición permanente'}</span></p>
      <div className="odo-tooth-card-actions">
        <button type="button" className="secondary" disabled={!canEdit || busy} aria-pressed={view === 'register'} onClick={() => { setNotice(''); setView('register'); }}>Registrar hallazgos clínicos</button>
        <button type="button" className="secondary" disabled={busy} aria-pressed={view === 'history'} onClick={() => { setNotice(''); setView('history'); }}>Ver historial de la pieza</button>
      </div>
      {error && <p role="alert" className="odo-tooth-error">{error}</p>}
      {notice && <p role="status" className="odo-tooth-success">{notice}</p>}
      {busy && <p role="status">{saving.current ? 'Guardando cambios…' : 'Cargando información de la pieza…'}</p>}
      {view === 'register' && context && <>
        {!context.canRecord && <p className="odo-readonly">{context.readOnlyReason || 'Esta pieza se encuentra en un registro de solo lectura.'}</p>}
        <ToothFindingsPanel tooth={tooth} catalogs={catalogs} findings={findings} surfaces={surfaces} onSurfaces={onSurfaces} editable={writable}
          editIndex={editIndex} onEditDone={() => setEditIndex(null)} onChange={setFindings} onPendingChange={setPendingFinding} />
        <ul className="odo-tooth-local-findings">{findings.map((finding, index) => <li key={finding.id ?? index}><div><strong>{typeName(finding)}</strong><p>{zones(finding)}</p>{finding.observation && <p>{finding.observation}</p>}</div>
          {writable && <div className="actions"><button type="button" className="secondary" onClick={() => { setEditIndex(index); onSurfaces(finding.surfaceIds); }}>Editar</button><button type="button" className="secondary" onClick={() => { setEditIndex(null); setFindings(current => current.filter((_, i) => i !== index)); }}>Quitar</button></div>}</li>)}</ul>
        {!findings.length && <p>No hay hallazgos registrados en esta pieza.</p>}
        {context.canRecord && canEdit && <button type="button" className="primary-action" disabled={busy || pendingFinding} onClick={() => void save()}>Guardar cambios</button>}
        {pendingFinding && <p className="odo-tooth-note" role="status">Agrega el hallazgo o aplica su edición antes de guardar los cambios de la pieza.</p>}
        <p className="odo-tooth-note">La fecha y el odontólogo responsable se registran automáticamente en el servidor al guardar.</p>
      </>}
      {view === 'history' && <>
        <form className="odo-tooth-date-filter" onSubmit={event => { event.preventDefault(); if (from && to && from > to) { setError('La fecha inicial no puede ser posterior a la fecha final.'); return; } setFilter({ from, to, page: 1 }); }}>
          <label>Desde<input type="date" value={from} onChange={event => setFrom(event.target.value)} /></label>
          <label>Hasta<input type="date" value={to} onChange={event => setTo(event.target.value)} /></label>
          <button type="submit" className="secondary" disabled={busy}>Filtrar por fecha</button>
          {(filter.from || filter.to) && <button type="button" className="secondary" onClick={() => { setFrom(''); setTo(''); setFilter({ from: '', to: '', page: 1 }); }}>Limpiar fechas</button>}
        </form>
        {history && <><ol className="odo-tooth-timeline">{history.items.map(entry => <li key={entry.id}>
          <span className="odo-timeline-dot" aria-hidden="true">✓</span><div className="odo-timeline-body"><header><strong>{entry.action === 'REMOVED' ? 'Retiro de hallazgos' : entry.action === 'NO_CHANGE' ? 'Control sin cambios' : entry.source === 'LEGACY_EXAM' ? 'Registro histórico del examen' : 'Actualización clínica'}</strong><time dateTime={entry.recordedAt}>{localDate(entry.recordedAt)}</time></header>
            <p><b>{entry.source === 'LEGACY_EXAM' ? 'Profesional del examen' : 'Odontólogo responsable'}:</b> {entry.doctorName}</p>
            {entry.source === 'LEGACY_EXAM' && <p className="odo-tooth-note">Registro previo: la fecha y el profesional corresponden al examen; no acreditan la autoría de cada modificación.</p>}
            <div className="odo-timeline-findings"><ToothIllustration type={tooth.toothType} /><div>{entry.findings.length ? entry.findings.map((finding, index) => <p key={index}><strong>{typeName(finding)}</strong> · {zones(finding)}{finding.observation ? ` · ${finding.observation}` : ''}</p>) : <p>Sin hallazgos en el estado registrado.</p>}</div></div>
            {!!entry.beforeFindings.length && <details><summary>Estado anterior de la pieza</summary>{entry.beforeFindings.map((finding, index) => <p key={index}>{typeName(finding)} · {zones(finding)}{finding.observation ? ` · ${finding.observation}` : ''}</p>)}</details>}
            <p className="odo-timeline-action">{entry.examStatus === 'FINALIZED' ? 'Examen finalizado' : 'Examen en borrador'} · Fecha clínica: {localDate(entry.clinicalDate)}</p>
          </div></li>)}</ol>
          {!history.items.length && !busy && <p>No hay cambios registrados para esta pieza en las fechas seleccionadas.</p>}
          {history.total > history.pageSize && <nav className="actions" aria-label="Paginación del historial de la pieza"><button type="button" className="secondary" disabled={busy || history.page === 1} onClick={() => setFilter(current => ({ ...current, page: current.page - 1 }))}>Anterior</button><span>Página {history.page} de {Math.ceil(history.total / history.pageSize)}</span><button type="button" className="secondary" disabled={busy || history.page * history.pageSize >= history.total} onClick={() => setFilter(current => ({ ...current, page: current.page + 1 }))}>Siguiente</button></nav>}
        </>}
      </>}
      <p className="odo-current-tooth-state"><strong>Estado actual de la pieza {tooth.fdiCode}:</strong> {savedFindings.length ? savedFindings.map(typeName).join(', ') : 'No registrado'}</p>
    </div>}
  </aside>;
}
