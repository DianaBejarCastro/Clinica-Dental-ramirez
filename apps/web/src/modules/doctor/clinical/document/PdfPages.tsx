import { useEffect, useRef, useState } from 'react';
import { getDocument, GlobalWorkerOptions, type PDFDocumentProxy } from 'pdfjs-dist';
import workerUrl from 'pdfjs-dist/build/pdf.worker.min.mjs?url';
GlobalWorkerOptions.workerSrc = workerUrl;

export default function PdfPages({ blob }: { blob: Blob }) {
  const [pdf, setPdf] = useState<PDFDocumentProxy | null>(null), [page, setPage] = useState(1), [zoom, setZoom] = useState(100);
  const [text, setText] = useState(''), [error, setError] = useState(''), [loading, setLoading] = useState(true);
  const canvas = useRef<HTMLCanvasElement>(null);
  useEffect(() => {
    let live = true; let task: ReturnType<typeof getDocument> | undefined;
    void blob.arrayBuffer().then(buffer => {
      if (!live) return;
      task = getDocument({ data: new Uint8Array(buffer) });
      return task.promise.then(value => { if (live) setPdf(value); });
    }).catch(() => { if (live) { setError('No se pudo mostrar el PDF. Puedes descargar el documento.'); setLoading(false); } });
    return () => { live = false; void task?.destroy(); };
  }, [blob]);
  useEffect(() => {
    if (!pdf) return;
    let live = true; let rendering: ReturnType<Awaited<ReturnType<PDFDocumentProxy['getPage']>>['render']> | undefined;
    setLoading(true); setError(''); setText('');
    void pdf.getPage(page).then(async value => {
      if (!live || !canvas.current) return;
      const viewport = value.getViewport({ scale: 1.5 });
      canvas.current.width = viewport.width; canvas.current.height = viewport.height;
      rendering = value.render({ canvas: canvas.current, viewport });
      await rendering.promise;
      const content = await value.getTextContent();
      if (live) { setText(content.items.map(item => 'str' in item ? item.str : '').join(' ')); setLoading(false); }
    }).catch(() => { if (live) { setError('No se pudo mostrar esta página. Puedes descargar el documento.'); setLoading(false); } });
    return () => { live = false; rendering?.cancel(); };
  }, [pdf, page]);
  return <div className="clinical-document-viewer">
    <div className="clinical-document-toolbar" aria-label="Controles del documento">
      <button type="button" className="secondary" disabled={!pdf || page <= 1} onClick={() => setPage(value => value - 1)}>Anterior</button>
      <span aria-live="polite">Página {page} de {pdf?.numPages ?? '…'}</span>
      <button type="button" className="secondary" disabled={!pdf || page >= pdf.numPages} onClick={() => setPage(value => value + 1)}>Siguiente</button>
      <label>Zoom <select value={zoom} onChange={event => setZoom(Number(event.target.value))}>{[75, 100, 125, 150, 200, 300].map(value => <option key={value} value={value}>{value === 100 ? 'Ajustar al ancho' : `${value}%`}</option>)}</select></label>
    </div>
    {loading && <p role="status">Cargando página…</p>}{error && <p role="alert">{error}</p>}
    <div className="clinical-document-viewport" role="region" tabIndex={0} aria-label="Página del documento; desplázate para explorar">
      <canvas ref={canvas} style={{ width: `${zoom}%`, visibility: loading || error ? 'hidden' : 'visible' }} aria-hidden="true"/>
    </div>
    {text && <details><summary>Texto de la página {page}</summary><p className="clinical-document-text">{text}</p></details>}
  </div>;
}
