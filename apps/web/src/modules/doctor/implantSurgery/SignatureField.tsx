import { useEffect, useId, useRef, type PointerEvent } from 'react';
import type { SurgicalSignature } from './types';

export default function SignatureField({ label, value, disabled, onChange }: {
  label: string; value: SurgicalSignature; disabled: boolean; onChange: (signature: SurgicalSignature) => void;
}) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const drawing = useRef(false);
  const moved = useRef(false);
  const id = useId();
  useEffect(() => {
    const node = canvas.current;
    if (!node || !value.imageData) return;
    const image = new Image(); let live = true;
    image.onload = () => { if (live) { const context = node.getContext('2d'); context?.clearRect(0, 0, node.width, node.height); context?.drawImage(image, 0, 0, node.width, node.height); } };
    image.src = value.imageData;
    return () => { live = false; };
  }, [value.imageData, disabled]);
  function point(event: PointerEvent<HTMLCanvasElement>) {
    const rect = event.currentTarget.getBoundingClientRect();
    return [(event.clientX - rect.left) * event.currentTarget.width / rect.width, (event.clientY - rect.top) * event.currentTarget.height / rect.height];
  }
  function start(event: PointerEvent<HTMLCanvasElement>) {
    if (disabled || event.button !== 0) return;
    const context = event.currentTarget.getContext('2d'); if (!context) return;
    event.currentTarget.setPointerCapture(event.pointerId); drawing.current = true; moved.current = false;
    context.beginPath(); context.strokeStyle = '#294850'; context.lineWidth = 2.5; context.lineCap = 'round';
    const [x, y] = point(event); context.moveTo(x, y);
  }
  function move(event: PointerEvent<HTMLCanvasElement>) {
    if (!drawing.current) return;
    const context = event.currentTarget.getContext('2d'); const [x, y] = point(event);
    context?.lineTo(x, y); context?.stroke(); moved.current = true;
  }
  function finish(event: PointerEvent<HTMLCanvasElement>) {
    if (!drawing.current) return;
    drawing.current = false;
    if (event.currentTarget.hasPointerCapture(event.pointerId)) event.currentTarget.releasePointerCapture(event.pointerId);
    if (moved.current) onChange({ ...value, imageData: event.currentTarget.toDataURL('image/png') });
  }
  return <div className="implant-signature">
    <label>{label}<input value={value.signedName} maxLength={200} disabled={disabled}
      onChange={event => onChange({ ...value, signedName: event.target.value })} placeholder="Nombre de quien firma" /></label>
    {disabled ? <div className="implant-signature-preview">{value.imageData ? <img src={value.imageData} alt={`${label}: trazo guardado`} /> : <span>{value.signedName || 'Sin firma registrada'}</span>}</div>
      : <><canvas ref={canvas} width={600} height={140} aria-label={`Área de dibujo: ${label}`} aria-describedby={id}
        onPointerDown={start} onPointerMove={move} onPointerUp={finish} onPointerCancel={finish} />
      <p id={id}>Dibuja la firma o registra el nombre usando el teclado.</p>
      <button type="button" className="secondary" onClick={() => { canvas.current?.getContext('2d')?.clearRect(0, 0, 600, 140); onChange({ ...value, imageData: null }); }}>Limpiar trazo de {label.toLocaleLowerCase('es')}</button></>}
  </div>;
}
