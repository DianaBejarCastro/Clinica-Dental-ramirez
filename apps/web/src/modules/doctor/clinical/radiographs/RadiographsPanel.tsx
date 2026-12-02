import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useClinicalDraft } from '../../../../services/useClinicalDraft';
import { api, ApiError } from '../../../../services/api';
import MediaDialog from '../../../gallery/MediaDialog';
import { localToday } from '../../../patient/PatientFields';
import '../../../gallery/gallery.css';
import './radiographs.css';

export const studyTypes = {
  PERIAPICAL: 'Periapical', BITEWING: 'Bitewing', OCCLUSAL: 'Oclusal', PANORAMIC: 'Panorámica',
  CEPHALOMETRIC: 'Cefalométrica', CBCT: 'CBCT (imagen exportada)', OTHER: 'Otra',
} as const;
export interface RadiographFile { id: string; fileName: string; mimeType: string; sizeBytes: number; width: number; height: number }
export interface RadiographStudy {
  id: string; studyType: string; acquiredOn: string; uploadedAt: string; uploadedBy: string;
  region: string | null; dentalToothId: number | null; notes: string | null; findings: string | null;
  clinicalEncounterId: string | null; files: RadiographFile[];
}
export interface RadiographPage { items: RadiographStudy[]; total: number; page: number; pageSize: number; storageAvailable: boolean }
const limit = 20 * 1024 * 1024;
const date = (value: string) => new Date(value + 'T12:00:00').toLocaleDateString('es-BO');
const errorMessage = (error: unknown) => error instanceof ApiError && [401, 403, 404].includes(error.status)
  ? 'No tienes acceso a estas radiografías o ya no están disponibles.'
  : 'No se pudo completar la operación. Inténtalo nuevamente.';

function StudyFile({ file, path, available }: { file: RadiographFile; path: string; available: boolean }) {
  const [url, setUrl] = useState<string | null>(null), [busy, setBusy] = useState(false);
  const [error, setError] = useState(''), [expanded, setExpanded] = useState(false), [zoom, setZoom] = useState(100);
  const generation = useRef(0), objectUrls = useRef(new Set<string>());
  useEffect(() => () => { generation.current++; objectUrls.current.forEach(value => URL.revokeObjectURL(value)); objectUrls.current.clear(); }, []);
  async function content(download: boolean) {
    const current = generation.current; setBusy(true); setError('');
    try {
      const blob = await api<Blob>(`${path}/content?download=${download}`, 'GET', undefined, 'blob');
      if (current !== generation.current) return;
      if (!['image/png', 'image/jpeg'].includes(blob.type)) throw new Error('Unsupported image');
      const next = URL.createObjectURL(blob); objectUrls.current.add(next);
      if (download) {
        const link = document.createElement('a'); link.href = next; link.download = file.fileName; document.body.append(link); link.click(); link.remove();
        window.setTimeout(() => { URL.revokeObjectURL(next); objectUrls.current.delete(next); }, 1000);
      } else setUrl(next);
    } catch (reason) { if (current === generation.current) {
      if (reason instanceof ApiError && [401, 403, 404].includes(reason.status)) {
        objectUrls.current.forEach(value => URL.revokeObjectURL(value)); objectUrls.current.clear(); setUrl(null); setExpanded(false);
      }
      setError(errorMessage(reason));
    } }
    finally { if (current === generation.current) setBusy(false); }
  }
  return <div className="radiograph-file">
    <strong>{file.fileName}</strong><small>{(file.sizeBytes / 1024 / 1024).toLocaleString('es-BO', { maximumFractionDigits: 2 })} MB · {file.width} × {file.height} px</small>
    {url && <img className="radiograph-preview" src={url} alt={`Radiografía: ${file.fileName}`} onError={() => { setError('No se pudo mostrar la imagen. Puedes intentar descargar el original.'); setUrl(null); }} />}
    <div className="actions">
      {!url ? <button type="button" className="secondary" disabled={busy || !available} onClick={() => void content(false)}>Ver imagen</button>
        : <button type="button" className="secondary" onClick={() => { setZoom(100); setExpanded(true); }}>Ampliar imagen</button>}
      <button type="button" className="secondary" disabled={busy || !available} onClick={() => void content(true)}>Descargar original</button>
    </div>
    {busy && <p role="status">Cargando archivo…</p>}{error && <p role="alert" className="error">{error}</p>}
    {expanded && url && <MediaDialog title={`Radiografía: ${file.fileName}`} onClose={() => setExpanded(false)}>
      <div className="radiograph-zoom-controls"><label>Zoom <input type="range" min="100" max="400" step="25" value={zoom} onChange={e => setZoom(Number(e.target.value))} /></label><output aria-live="polite">{zoom}%</output><button type="button" className="secondary" onClick={() => setZoom(100)}>Restablecer zoom</button></div>
      <div className="radiograph-zoom-viewport" tabIndex={0} role="region" aria-label="Imagen ampliada; desplázate para explorar"><img src={url} alt={`Radiografía ampliada: ${file.fileName}`} style={{ width: `${zoom}%` }} /></div>
      <p className="muted">La ampliación no modifica el archivo original.</p>
      <button type="button" className="secondary" disabled={busy || !available} onClick={() => void content(true)}>Descargar original</button>
    </MediaDialog>}
  </div>;
}

export default function RadiographsPanel({ patientId, encounterId, canUpload }: { patientId: string; encounterId: string | null; canUpload: boolean }) {
  const root = `/api/doctor/patients/${encodeURIComponent(patientId)}/radiographs`;
  const [page, setPage] = useState(1), [revision, setRevision] = useState(0), [data, setData] = useState<RadiographPage | null>(null);
  const [loading, setLoading] = useState(true), [busy, setBusy] = useState(false), [error, setError] = useState(''), [success, setSuccess] = useState('');
  const [uploadDirty, setUploadDirty] = useState(false);
  useClinicalDraft('radiograph-upload', uploadDirty || busy, async () => { throw new Error('Guarda el estudio radiográfico antes de cambiar de tratamiento o finalizar la consulta.'); });
  const generation = useRef(0);
  useEffect(() => { generation.current++; return () => { generation.current++; }; }, [root]);
  useEffect(() => {
    let live = true; setLoading(true); setData(null); setError('');
    api<RadiographPage>(`${root}?page=${page}&pageSize=20`).then(next => { if (live) setData(next); }).catch(reason => { if (live) setError(errorMessage(reason)); }).finally(() => { if (live) setLoading(false); });
    return () => { live = false; };
  }, [root, page, revision]);
  async function upload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); if (!canUpload || busy || !data?.storageAvailable) return;
    const form = event.currentTarget, body = new FormData(form);
    const files = Array.from((form.elements.namedItem('Files') as HTMLInputElement).files ?? []);
    setError(''); setSuccess('');
    if (files.length < 1 || files.length > 6) { setError('Selecciona entre 1 y 6 archivos PNG o JPEG.'); return; }
    if (files.some(file => !['image/png', 'image/jpeg'].includes(file.type) || !/\.(png|jpe?g)$/i.test(file.name))) { setError('Solo se admiten archivos PNG y JPEG. DICOM no está disponible.'); return; }
    if (files.some(file => file.size <= 0 || file.size > limit) || files.reduce((sum, file) => sum + file.size, 0) > 3 * limit) { setError('Cada archivo debe ocupar entre 1 byte y 20 MB; el estudio no puede superar 60 MB.'); return; }
    body.delete('Files'); files.forEach(file => body.append('Files', file));
    if (encounterId) body.set('ClinicalEncounterId', encounterId);
    const current = generation.current; setBusy(true);
    try {
      await api<{ id: string }>(root, 'POST', body);
      if (current !== generation.current) return;
      form.reset(); setUploadDirty(false); setSuccess('Estudio radiográfico registrado. Los archivos originales se conservan sin modificaciones.'); setPage(1); setRevision(value => value + 1);
    } catch (reason) { if (current === generation.current) setError(errorMessage(reason)); }
    finally { if (current === generation.current) setBusy(false); }
  }
  return <section className="card radiographs-panel" aria-labelledby="radiographs-title">
    <h2 id="radiographs-title">Radiografías</h2><p className="muted">Estudios por fecha de adquisición. Imágenes PNG y JPEG; sin visor DICOM ni reconstrucción volumétrica CBCT.</p>
    {loading && <p role="status">Cargando radiografías…</p>}{error && <p role="alert" className="error">{error}</p>}{success && <p role="status" className="success">{success}</p>}
    {!loading && !data && <button type="button" className="secondary" onClick={() => setRevision(value => value + 1)}>Reintentar</button>}
    {data && !data.storageAvailable && <p role="status">El almacenamiento privado no está disponible. Puedes consultar los datos de los estudios; la carga y los archivos estarán disponibles cuando se configure.</p>}
    {canUpload && data && <details className="radiograph-upload"><summary>Agregar estudio radiográfico</summary><form onChange={() => setUploadDirty(true)} onSubmit={event => void upload(event)}>
      <fieldset disabled={busy || !data.storageAvailable}><legend>Nuevo estudio</legend><div className="clinical-fields">
        <label>Tipo de radiografía<select name="StudyType" defaultValue="PANORAMIC" required>{Object.entries(studyTypes).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select></label>
        <label>Fecha de adquisición<input name="AcquiredOn" type="date" required max={localToday()} /></label>
        <label>Región anatómica (opcional)<input name="Region" maxLength={200} /></label>
        <label>Notas clínicas (opcional)<textarea name="Notes" maxLength={4000} /></label>
        <label>Hallazgos registrados (opcional)<textarea name="Findings" maxLength={4000} /></label>
        <label>Archivos originales<input name="Files" type="file" accept="image/png,image/jpeg,.png,.jpg,.jpeg" multiple required aria-describedby="radiograph-file-help" /></label>
      </div><p id="radiograph-file-help" className="muted">De 1 a 6 imágenes. Máximo 20 MB por archivo y 60 MB por estudio. Se preservan los originales; no pueden reemplazarse ni eliminarse desde este panel.</p>
        <button type="submit" className="primary-action">{busy ? 'Guardando estudio…' : 'Guardar estudio'}</button>
        <button type="reset" className="secondary" disabled={busy} onClick={() => setUploadDirty(false)}>Cancelar carga</button>
      </fieldset></form></details>}
    {data && !loading && <>
      {data.items.length === 0 ? <p>No hay estudios radiográficos registrados.</p> : <ol className="radiograph-studies">{data.items.map(study => <li key={study.id}>
        <article className="radiograph-study"><h3>{studyTypes[study.studyType as keyof typeof studyTypes] ?? study.studyType} · <time dateTime={study.acquiredOn}>{date(study.acquiredOn)}</time></h3>
          <p className="muted">Carga: <time dateTime={study.uploadedAt}>{new Date(study.uploadedAt).toLocaleString('es-BO')}</time> · {study.uploadedBy}</p>
          {study.region && <p><strong>Región:</strong> {study.region}</p>}{study.notes && <p className="radiograph-text"><strong>Notas:</strong> {study.notes}</p>}{study.findings && <p className="radiograph-text"><strong>Hallazgos:</strong> {study.findings}</p>}
          <div className="radiograph-files">{study.files.map(file => <StudyFile key={`${root}/${study.id}/${file.id}`} file={file} path={`${root}/${study.id}/files/${file.id}`} available={data.storageAvailable} />)}</div>
        </article>
      </li>)}</ol>}
      {data.total > data.pageSize && <nav aria-label="Paginación de radiografías" className="actions"><button type="button" className="secondary" disabled={page <= 1 || busy} onClick={() => setPage(value => value - 1)}>Anterior</button><span>Página {page} de {Math.ceil(data.total / data.pageSize)}</span><button type="button" className="secondary" disabled={page * data.pageSize >= data.total || busy} onClick={() => setPage(value => value + 1)}>Siguiente</button></nav>}
    </>}
  </section>;
}
