import { useEffect, useState } from 'react';
import { api } from '../../../../services/api';
import { usePermissions } from '../../../admin/shared';

interface Procedure { name: string; description: string | null; toothNumber: number | null; toothSurface: string | null; quantity: number; status: string; updatedAt: string }
interface Plan { id: string; title: string; status: string; createdAt: string; procedures: Procedure[] }
interface Episode { id: string; title: string; status: string; doctor: string; startedAt: string; completedAt: string | null; plans: Plan[] }
interface RecordData { sections: { title: string; lines: string[] }[]; treatments: Episode[]; careAppointments: { id: string; date: string; time: string; episodeId: string | null }[] }
const statuses: Record<string, string> = { OPEN: 'Abierto', CLOSED: 'Cerrado', DRAFT: 'Borrador', PROPOSED: 'Propuesto', ACCEPTED: 'Aceptado', IN_PROGRESS: 'En curso', COMPLETED: 'Completado', CANCELLED: 'Cancelado', DONE: 'Realizado' };
const date = (value: string) => {
  const parsed = new Date(value);
  return Number.isNaN(parsed.getTime()) ? 'Fecha no disponible' : parsed.toLocaleString('es-BO', {
    timeZone: 'America/La_Paz', day: '2-digit', month: '2-digit', year: 'numeric',
    hour: '2-digit', minute: '2-digit', hour12: false,
  });
};
export default function SharedClinicalHistory({ patientId, treatmentsOnly = false }: { patientId: string; treatmentsOnly?: boolean }) {
  const can = usePermissions();
  const [data, setData] = useState<RecordData | null>(null);
  const [error, setError] = useState(false);
  useEffect(() => {
    const controller = new AbortController(); setData(null); setError(false);
    api<RecordData>(`/api/doctor/patients/${encodeURIComponent(patientId)}/history/document/record`, 'GET', undefined, 'json', controller.signal)
      .then(value => { if (!controller.signal.aborted) setData(value); })
      .catch(() => { if (!controller.signal.aborted) setError(true); });
    return () => controller.abort();
  }, [patientId]);
  if (error) return <p role="alert">No se pudo consultar el historial compartido.</p>;
  if (!data) return <p role="status">Cargando historial compartido…</p>;
  if (treatmentsOnly) return <section className="clinical-document" aria-label="Tratamientos del paciente">
    <h2>Tratamientos del paciente</h2>
    <p>Todos los episodios registrados en la clínica, independientemente de la última cita. Los registros originales se conservan.</p>
    <p className="clinical-document-meta">Fechas y horas en Bolivia (UTC−4). El profesional indicado es el responsable del episodio.</p>
    {(can('clinical_history.create') || can('clinical_history.update')) && data.careAppointments.length > 0 && <details>
      <summary>Continuar atención en una cita propia</summary>
      <p>Los cambios se realizan desde la consulta autorizada; abrir el historial no modifica registros anteriores.</p>
      <ul>{data.careAppointments.map(appointment => <li key={appointment.id}><a href={`#/doctor/consultation?appointment=${encodeURIComponent(appointment.id)}`}>Abrir consulta · {appointment.date} · {appointment.time}</a></li>)}</ul>
    </details>}
    {!data.treatments.length && <p>No hay episodios de tratamiento registrados para este paciente.</p>}
    {data.treatments.map(episode => <details className="clinical-document-section" key={episode.id} open>
      <summary>{episode.title} · {statuses[episode.status] ?? episode.status}</summary>
      <p>Profesional responsable: {episode.doctor} · Inicio: {date(episode.startedAt)}{episode.completedAt && ` · Cierre: ${date(episode.completedAt)}`}</p>
      {!episode.plans.length && <p>Este episodio aún no tiene un plan registrado.</p>}
      {episode.plans.map(plan => <section className="clinical-document-plan" key={plan.id} aria-label={plan.title}>
        <h3>{plan.title}</h3><p className="clinical-document-meta">{statuses[plan.status] ?? plan.status} · Registro: <time dateTime={plan.createdAt}>{date(plan.createdAt)}</time></p>
        {!plan.procedures.length ? <p>Sin procedimientos registrados.</p> : <div className="clinical-document-table" role="region" aria-label={`Procedimientos de ${plan.title}`} tabIndex={0}>
          <table>
            <caption>Procedimientos registrados · {plan.title}</caption>
            <thead><tr><th scope="col">Procedimiento</th><th scope="col">Pieza / superficie</th><th scope="col">Cantidad</th><th scope="col">Estado</th><th scope="col">Última actualización</th></tr></thead>
            <tbody>{plan.procedures.map((procedure, index) => <tr key={index}>
              <th scope="row">{procedure.name}{procedure.description && <p className="clinical-document-description">{procedure.description}</p>}</th>
              <td>{procedure.toothNumber ?? 'No especificada'}{procedure.toothSurface && ` · ${procedure.toothSurface}`}</td>
              <td>{procedure.quantity}</td><td>{statuses[procedure.status] ?? procedure.status}</td>
              <td><time dateTime={procedure.updatedAt}>{date(procedure.updatedAt)}</time></td>
            </tr>)}</tbody>
          </table>
        </div>}
      </section>)}
    </details>)}
  </section>;
  return <section className="clinical-document"><h3>Historial clínico compartido</h3><p>Consulta cada sección del expediente. Se conservan el contenido y la atribución de las entradas originales.</p>
    {data.sections.map((section, index) => <details className="clinical-document-section" key={section.title} open={index === 1}>
      <summary>{section.title}</summary><div className="clinical-document-lines">{section.lines.map((line, i) => <p key={i}>{line}</p>)}</div>
    </details>)}
  </section>;
}
