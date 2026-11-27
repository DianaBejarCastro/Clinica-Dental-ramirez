import { lazy, Suspense, useEffect, useRef, useState } from 'react';
import { api, getSession, subscribe } from '../../../../services/api';
import MediaDialog from '../../../gallery/MediaDialog';
import '../../../gallery/gallery.css';
import './clinical-document.css';

const PdfPages = lazy(() => import('./PdfPages'));
const failure = 'No se pudo abrir el documento o completar la operación. Inténtalo nuevamente.';
export default function ClinicalDocumentActions({ patientId }: { patientId: string }) {
  const [form, setForm] = useState('complete');
  return <><label>Documento clínico<select value={form} onChange={e=>setForm(e.target.value)}>
    <option value="complete">Historia clínica completa</option><option value="medical">Antecedentes médicos</option>
    <option value="odontogram">Odontograma</option><option value="periodontal">Periodontograma</option>
    <option value="treatment">Plan de tratamiento</option><option value="progress">Evolución clínica</option>
    <option value="radiographs">Informe de estudios radiográficos</option>
  </select></label><PatientDocumentActions key={patientId+form} patientId={patientId} form={form}/></>;
}
function PatientDocumentActions({ patientId, form }: { patientId: string; form: string }) {
  const [open, setOpen] = useState(false), [blob, setBlob] = useState<Blob | null>(null);
  const [url, setUrl] = useState(''), [busy, setBusy] = useState(false), [error, setError] = useState('');
  const [printReady, setPrintReady] = useState(false);
  const request = useRef<AbortController | null>(null), urls = useRef(new Set<string>());
  const frame = useRef<HTMLIFrameElement>(null);
  const path = `/api/doctor/patients/${encodeURIComponent(patientId)}/history/document`;
  function clear() {
    request.current?.abort(); request.current = null;
    urls.current.forEach(value => URL.revokeObjectURL(value)); urls.current.clear();
  }
  useEffect(() => {
    const owner = getSession()?.user.id;
    const unsubscribe = subscribe(() => { if (getSession()?.user.id !== owner) close(); });
    return () => { unsubscribe(); clear(); };
  }, [patientId]);
  function close() { clear(); setOpen(false); setBlob(null); setUrl(''); setBusy(false); setError(''); setPrintReady(false); }
  function download(value: string) {
    const link = document.createElement('a'); link.href = value; link.download = 'historia-clinica.pdf';
    document.body.append(link); link.click(); link.remove();
  }
  async function perform(action: 'view' | 'download' | 'print') {
    if (action === 'view') {
      clear(); setBlob(null); setUrl(''); setPrintReady(false);
    }
    request.current?.abort(); const controller = new AbortController(); request.current = controller;
    setBusy(true); setError(''); if (action === 'view') setOpen(true);
    try {
      if (blob && url && action !== 'view') {
        await api(path + '/events', 'POST', { action }, 'json', controller.signal);
        if (controller.signal.aborted) return;
        if (action === 'download') download(url);
        else { if (!frame.current?.contentWindow) throw new Error(); frame.current.contentWindow.print(); }
      } else {
        const value = await api<Blob>(`${path}?download=${action === 'download'}&form=${encodeURIComponent(form)}`, 'GET', undefined, 'blob', controller.signal);
        if (controller.signal.aborted) return;
        if (value.type !== 'application/pdf' || !value.size) throw new Error();
        const next = URL.createObjectURL(value); urls.current.add(next);
        if (action === 'download') {
          download(next);
          window.setTimeout(() => { URL.revokeObjectURL(next); urls.current.delete(next); }, 1000);
        } else { setBlob(value); setUrl(next); }
      }
    } catch { if (!controller.signal.aborted) setError(failure); }
    finally { if (!controller.signal.aborted) setBusy(false); }
  }
  return <div className="clinical-document-actions">
    <div className="actions"><button type="button" className="secondary" disabled={busy} onClick={() => void perform('view')}>Ver documento</button><button type="button" className="secondary" disabled={busy} onClick={() => void perform('download')}>Descargar PDF</button></div>
    {!open && busy && <p role="status">Preparando documento…</p>}{!open && error && <p role="alert">{error}</p>}
    {open && <MediaDialog title="Historia clínica · Documento PDF" onClose={close}>
      <div className="clinical-document-toolbar"><button type="button" disabled={busy || !blob} onClick={() => void perform('download')}>Descargar PDF</button><button type="button" disabled={busy || !blob || !printReady} onClick={() => void perform('print')}>Imprimir</button></div>
      {busy && <p role="status">Preparando documento…</p>}{error && <p role="alert">{error}</p>}
      {blob && <Suspense fallback={<p role="status">Cargando visor…</p>}><PdfPages blob={blob}/></Suspense>}
      {url && <iframe ref={frame} src={url} title="Documento para impresión" className="clinical-document-print" aria-hidden="true" tabIndex={-1} onLoad={() => setPrintReady(true)}/>}
    </MediaDialog>}
  </div>;
}
