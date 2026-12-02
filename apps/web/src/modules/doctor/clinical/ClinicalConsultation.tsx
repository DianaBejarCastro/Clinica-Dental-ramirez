
import SharedClinicalHistory from './document/SharedClinicalHistory';
import ClinicalDocumentActions from './document/ClinicalDocumentActions';
import RadiographsPanel from './radiographs/RadiographsPanel';
import PeriodontalPanel from '../periodontal/PeriodontalPanel';
import OdontogramPanel from '../odontogram/OdontogramPanel';
import {
  useEffect,
  useRef,
  useState,
  type FormEvent
} from 'react';
import AdminLayout from '../../../layouts/AdminLayout';

import { api } from '../../../services/api';
import {
  PageTitle,
  useAction,
  usePermissions,
  Feedback
} from '../../admin/shared';
import MedicalReview, {
  initialReview,
  MedicalSummary
} from './MedicalReview';
import type {
  AdmissionSaveInput,
  Anamnesis,
  Context,
  History,
  ReviewInput
} from './types';
import './clinical-care.css';
import PainIntensitySelector from './PainIntensitySelector';
import PatientAdmissionSheet from './PatientAdmissionSheet';
import ClinicalMedicalAlerts from './ClinicalMedicalAlerts';
import ClinicalPatientHeader from './ClinicalPatientHeader';

const tabs = [
  'Ficha del paciente',
  'Consulta actual',
  'Antecedentes médicos',
  'Odontograma',
  'Periodontograma',
  'Nota clínica',
  'Plan de tratamiento',
  'Radiografías',
  'Historial'
] as const;

const soapFields = [
  ['subjective', 'S — Subjetivo'],
  ['objective', 'O — Objetivo'],
  ['assessment', 'A — Evaluación'],
  ['plan', 'P — Plan']
] as const;

const yesNo = [
  ['isPainConstant', '¿El dolor es constante?'],
  ['coldSensitivity', '¿Duele con el frío?'],
  ['heatSensitivity', '¿Duele con el calor?'],
  ['painWhenChewing', '¿Duele al masticar?'],
  ['wakesFromPain', '¿El dolor le despierta?']
] as const;

const money = (value: number) =>
  `${value.toLocaleString('es-BO', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  })} Bs`;

/* ==========================================================
   FICHA DEL PACIENTE / ADMISIÓN
   Utiliza exclusivamente datos disponibles en Context.
   No modifica registros ni crea endpoints ficticios.
   ========================================================== */



/* ==========================================================
   CONSULTA CLÍNICA EXISTENTE
   ========================================================== */

export default function ClinicalConsultation({
  appointmentId = '',
  patientId
}: {
  appointmentId?: string;
  patientId?: string;
}) {
  const permissions = usePermissions();
  const action = useAction();

  const readOnly = !!patientId;

  const can = (permission: string) =>
    permissions(permission) &&
    (!readOnly || permission.endsWith('.view'));

  const [data, setData] = useState<Context | null>(null);
  const [loading, setLoading] = useState(true);

  const [tab, setTab] = useState<string>(
    patientId ? 'Ficha del paciente' : 'Consulta actual'
  );

  const [episode, setEpisode] = useState('');
  const [review, setReview] = useState<ReviewInput>(
    initialReview(null)
  );
  const [history, setHistory] = useState<History | null>(null);
  const [historyLoading, setHistoryLoading] = useState(false);
  const [odontogramVisited, setOdontogramVisited] = useState(false);
  const [periodontalVisited, setPeriodontalVisited] = useState(false);

  const paymentKey = useRef(crypto.randomUUID());

  const contextUrl = patientId
    ? `/api/doctor/me/patients/${encodeURIComponent(patientId)}/clinical`
    : `/api/doctor/appointments/${encodeURIComponent(appointmentId)}/clinical`;

  const base =
    `/api/doctor/appointments/${encodeURIComponent(
      data?.appointment.id ?? appointmentId
    )}/clinical`;

  const historyUrl = patientId
    ? `/api/doctor/me/patients/${encodeURIComponent(patientId)}/history`
    : base + '/history';

  async function load() {
    const next = await api<Context>(contextUrl);
    setData(next);
    setReview(initialReview(next.latestReview));
    setHistory(null);
  }

  async function saveAdmission(input: AdmissionSaveInput) {
    await api<Context['admission']>(
      `/api/doctor/me/patients/${encodeURIComponent(data?.patient.id || patientId || '')}/admission`,
      'PUT',
      input
    );
    await load();
  }

  useEffect(() => {
    let live = true;
    setLoading(true);

    api<Context>(contextUrl)
      .then(next => {
        if (live) {
          setData(next);
          setReview(initialReview(next.latestReview));
        }
      })
      .catch(e => {
        if (live) action.setError(e.message);
      })
      .finally(() => {
        if (live) setLoading(false);
      });

    return () => {
      live = false;
    };
  }, [contextUrl]);

  useEffect(() => {
    if (readOnly && tab === 'Antecedentes médicos') {
      setOdontogramVisited(true);
      setTab('Odontograma');
    }
  }, [readOnly, tab]);

  useEffect(() => {
    if (!data) return;

    let live = true;
    setHistoryLoading(true);

    api<History>(historyUrl)
      .then(next => {
        if (live) setHistory(next);
      })
      .catch(e => {
        if (live) action.setError(e.message);
      })
      .finally(() => {
        if (live) setHistoryLoading(false);
      });

    return () => {
      live = false;
    };
  }, [readOnly, base, data?.patient.id]);

  async function write(
    path: string,
    method: string,
    body: unknown
  ) {
    if (readOnly) return;

    await api(base + path, method, body);
    await load();
  }

  function start(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const form = new FormData(event.currentTarget);

    const n: Record<string, unknown> = {
      chiefComplaint: form.get('chiefComplaint'),
      painSince: form.get('painSince'),
      painMedicationTaken:
        form.get('painMedicationTaken') || null,
      painIntensity:
        form.get('painIntensity') == null ||
        form.get('painIntensity') === ''
          ? null
          : Number(form.get('painIntensity')),
      initialObservations:
        form.get('initialObservations') || null
    };

    for (const [key] of yesNo) {
      n[key] =
        form.get(key) === ''
          ? null
          : form.get(key) === 'true';
    }

    void action.run(
      () =>
        write('/start', 'POST', {
          treatmentEpisodeId: episode || null,
          title: form.get('title') || null,
          anamnesis: episode ? null : n,
          review
        }),
      'Consulta iniciada.'
    );
  }

  function anamnesis(n: Anamnesis) {
    return (
      <dl className="clinical-anamnesis">
        <dt>Motivo</dt>
        <dd>{n.chiefComplaint}</dd>
        <dt>Desde cuándo</dt>
        <dd>{n.painSince}</dd>

        {yesNo.map(([key, label]) => (
          <div key={key}>
            <dt>{label}</dt>
            <dd>
              {n[key] == null
                ? 'No registrado'
                : n[key]
                  ? 'Sí'
                  : 'No'}
            </dd>
          </div>
        ))}

        <dt>Medicación referida</dt>
        <dd>{n.painMedicationTaken || 'No registrada'}</dd>
        <dt>Intensidad</dt>
        <dd>{n.painIntensity ?? 'No registrada'}</dd>
        <dt>Observaciones</dt>
        <dd>{n.initialObservations || 'Sin observaciones'}</dd>
      </dl>
    );
  }

  const currentEpisode = data?.episodes.find(
    x => x.id === (data.encounter?.treatmentEpisodeId || episode)
  );

  const note = data?.encounter?.soap;
  const plan = data?.plan;

  return (
    <AdminLayout
      path={readOnly ? '/doctor/patients' : '/doctor/appointments'}
      doctorPortal
    >
      <div className="clinical-care">
        {!readOnly && (
          <>
            <a href="#/doctor/appointments">← Mis citas</a>
            <PageTitle page="/doctor/consultation" />
          </>
        )}

        <Feedback {...action} />

        {loading && (
          <p role="status">Cargando consulta…</p>
        )}

        {data && !loading && (
          <>
            {!readOnly && (
              <ClinicalPatientHeader
                patient={data.patient}
                appointment={data.appointment}
                historical={false}
              />
            )}

            {/* SUBNAVEGACIÓN HORIZONTAL */}
            <nav
              className="clinical-tabs"
              aria-label="Secciones de consulta"
            >
              {tabs
                .filter(
                  t =>
                    (!readOnly || t !== 'Consulta actual') &&
                    (!readOnly || t !== 'Antecedentes médicos') &&
                    (
                      t !== 'Plan de tratamiento' ||
                      can('treatments.view')
                    )
                )
                .map(t => (
                  <button
                    key={t}
                    type="button"
                    className="clinical-tabs__button"
                    aria-pressed={tab === t}
                    onClick={() => {
                      setTab(t);

                      if (t === 'Odontograma') {
                        setOdontogramVisited(true);
                      }

                      if (t === 'Periodontograma') {
                        setPeriodontalVisited(true);
                      }

                      if (t === 'Historial' && !readOnly) {
                        setHistoryLoading(true);

                        void api<History>(historyUrl)
                          .then(setHistory)
                          .catch(e => action.setError(e.message))
                          .finally(() =>
                            setHistoryLoading(false)
                          );
                      }
                    }}
                  >
                    {t}
                  </button>
                ))}
            </nav>

            {!readOnly && (
              <ClinicalMedicalAlerts
                key={base + (data.latestReview?.id ?? '')}
                review={data.latestReview}
                loadHistory={() => api<History>(historyUrl)}
                onUpdate={
                  data.encounter?.status === 'OPEN' &&
                  can('clinical_history.update')
                    ? () => setTab('Antecedentes médicos')
                    : undefined
                }
              />
            )}

            {/* FICHA DEL PACIENTE / ADMISIÓN */}
            {tab === 'Ficha del paciente' && (
              <PatientAdmissionSheet
                patient={data.patient}
                appointment={data.appointment}
                admission={data.admission}
                latestReview={data.latestReview}
                canEdit={permissions('clinical_history.update')}
                canPrint={permissions('clinical_history.view')}
                onSave={saveAdmission}
                onNext={() =>
                  readOnly
                    ? (setOdontogramVisited(true), setTab('Odontograma'))
                    : setTab('Consulta actual')
                }
                onMedical={() =>
                  readOnly
                    ? (setOdontogramVisited(true), setTab('Odontograma'))
                    : setTab('Antecedentes médicos')
                }
                onOdontogram={() => {
                  setOdontogramVisited(true);
                  setTab('Odontograma');
                }}
                onTreatments={() =>
                  setTab('Plan de tratamiento')
                }
              />
            )}

            {/* RADIOGRAFÍAS */}
            {tab === 'Radiografías' && (
              <RadiographsPanel
                key={data.patient.id + contextUrl}
                patientId={data.patient.id}
                encounterId={
                  readOnly
                    ? null
                    : data.encounter?.id ?? null
                }
                canUpload={can('clinical_history.create')}
              />
            )}

            {/* PERIODONTOGRAMA */}
            {periodontalVisited && (
              <div hidden={tab !== 'Periodontograma'}>
                <PeriodontalPanel
                  key={data.patient.id + appointmentId}
                  patientId={data.patient.id}
                  encounterId={data.encounter?.id ?? null}
                  readOnly={readOnly}
                />
              </div>
            )}

            {/* ODONTOGRAMA */}
            {odontogramVisited && (
              <div hidden={tab !== 'Odontograma'}>
                <OdontogramPanel
                  key={data.patient.id + appointmentId}
                  patientId={data.patient.id}
                  encounterId={data.encounter?.id ?? null}
                  readOnly={readOnly}
                  patient={data.patient}
                  appointment={data.appointment}
                  admission={data.admission ?? null}
                  latestReview={data.latestReview}
                  episodes={data.episodes}
                  canPrint={can('clinical_history.view')}
                  onNext={() => {
                    setPeriodontalVisited(true);
                    setTab('Periodontograma');
                  }}
                />
              </div>
            )}

            {/* CONSULTA ACTUAL */}
            {tab === 'Consulta actual' && (
              <section className="card">
                <h2>
                  {data.encounter
                    ? 'Sesión clínica'
                    : 'Iniciar consulta'}
                </h2>

                {!data.encounter ? (
                  <form onSubmit={start}>
                    <fieldset
                      disabled={
                        action.busy ||
                        !can('clinical_history.create')
                      }
                    >
                      <label>
                        Tratamiento
                        <select
                          value={episode}
                          onChange={e =>
                            setEpisode(e.target.value)
                          }
                        >
                          <option value="">
                            Nuevo tratamiento
                          </option>
                          {data.episodes
                            .filter(x => x.status === 'OPEN')
                            .map(x => (
                              <option key={x.id} value={x.id}>
                                {x.title}
                              </option>
                            ))}
                        </select>
                      </label>

                      {!episode ? (
                        <>
                          <label>
                            Título del tratamiento
                            <input
                              name="title"
                              required
                              maxLength={200}
                            />
                          </label>

                          <h3>Anamnesis inicial</h3>

                          <div className="clinical-fields">
                            <label>
                              ¿Qué le molesta?
                              <textarea
                                name="chiefComplaint"
                                required
                                maxLength={8000}
                              />
                            </label>

                            <label>
                              ¿Desde cuándo presenta dolor?
                              <input
                                name="painSince"
                                required
                                maxLength={8000}
                              />
                            </label>

                            {yesNo.map(([key, label]) => (
                              <label key={key}>
                                {label}
                                <select name={key}>
                                  <option value="">
                                    No indicado
                                  </option>
                                  <option value="true">Sí</option>
                                  <option value="false">No</option>
                                </select>
                              </label>
                            ))}

                            <label>
                              ¿Ha tomado algo para aliviarlo?
                              Indique cuál
                              <input
                                name="painMedicationTaken"
                                maxLength={8000}
                              />
                            </label>

                            <PainIntensitySelector />

                            <label>
                              Observaciones iniciales
                              <textarea
                                name="initialObservations"
                                maxLength={8000}
                              />
                            </label>
                          </div>
                        </>
                      ) : currentEpisode?.anamnesis ? (
                        <>
                          <h3>Anamnesis inicial de referencia</h3>
                          {anamnesis(currentEpisode.anamnesis)}
                        </>
                      ) : null}

                      <MedicalSummary
                        review={data.latestReview}
                      />

                      <MedicalReview
                        key={
                          data.latestReview?.id ?? 'new'
                        }
                        latest={data.latestReview}
                        value={review}
                        onChange={setReview}
                      />

                      <button
                        className="primary-action"
                        disabled={
                          ![
                            'SCHEDULED',
                            'CONFIRMED',
                            'IN_PROGRESS'
                          ].includes(data.appointment.status)
                        }
                      >
                        Iniciar consulta
                      </button>
                    </fieldset>
                  </form>
                ) : (
                  <>
                    <p>
                      Sesión{' '}
                      {data.encounter.status === 'OPEN'
                        ? 'abierta'
                        : 'cerrada'}
                      {' · '}
                      {new Date(
                        data.encounter.startedAt
                      ).toLocaleString('es-BO')}
                    </p>

                    <h3>{currentEpisode?.title}</h3>

                    {currentEpisode?.anamnesis &&
                      anamnesis(currentEpisode.anamnesis)}

                    <h3>Resumen médico</h3>

                    <MedicalSummary
                      review={data.latestReview}
                    />

                    <button
                      className="secondary"
                      onClick={() =>
                        setTab('Antecedentes médicos')
                      }
                    >
                      Actualizar antecedentes
                    </button>
                  </>
                )}
              </section>
            )}

            {/* ANTECEDENTES MÉDICOS */}
            {tab === 'Antecedentes médicos' && !readOnly && (
              <section className="card">
                <h2>Antecedentes médicos</h2>

                <MedicalSummary
                  review={data.latestReview}
                />

                {data.encounter?.status === 'OPEN' &&
                can('clinical_history.update') ? (
                  <form
                    onSubmit={e => {
                      e.preventDefault();

                      void action.run(
                        () =>
                          write(
                            '/medical-history',
                            'POST',
                            review
                          ),
                        'Revisión registrada.'
                      );
                    }}
                  >
                    <MedicalReview
                      key={data.latestReview?.id ?? 'new'}
                      latest={data.latestReview}
                      value={review}
                      onChange={setReview}
                      disabled={action.busy}
                    />

                    <button
                      className="primary-action"
                      disabled={action.busy}
                    >
                      Guardar revisión
                    </button>
                  </form>
                ) : (
                  <p>
                    La revisión se registra al iniciar una
                    consulta o durante una sesión abierta.
                  </p>
                )}
              </section>
            )}

            {/* NOTA CLÍNICA */}
            {tab === 'Nota clínica' && (
              <section className="card">
                <h2>Nota clínica SOAP</h2>

                {note ? (
                  <form
                    key={note.revision}
                    onSubmit={e => {
                      e.preventDefault();

                      const form = new FormData(
                        e.currentTarget
                      );

                      void action.run(
                        () =>
                          write('/soap', 'PUT', {
                            ...Object.fromEntries(
                              soapFields.map(([key]) => [
                                key,
                                String(form.get(key) ?? '')
                              ])
                            ),
                            revision: note.revision,
                            sign:
                              (
                                e.nativeEvent as SubmitEvent
                              ).submitter?.getAttribute(
                                'value'
                              ) === 'sign'
                          }),
                        'Nota guardada.'
                      );
                    }}
                  >
                    <fieldset
                      disabled={
                        readOnly ||
                        note.status === 'SIGNED' ||
                        action.busy ||
                        !can('clinical_history.update')
                      }
                    >
                      <div className="clinical-fields">
                        {soapFields.map(([key, label]) => (
                          <label key={key}>
                            {label}
                            <textarea
                              name={key}
                              defaultValue={note[key]}
                              maxLength={8000}
                              rows={5}
                            />
                          </label>
                        ))}
                      </div>

                      {!readOnly &&
                        note.status !== 'SIGNED' && (
                          <div className="actions">
                            <button
                              className="primary-action"
                              value="draft"
                            >
                              Guardar borrador
                            </button>

                            <button
                              className="primary-action"
                              value="sign"
                            >
                              Firmar nota
                            </button>
                          </div>
                        )}
                    </fieldset>

                    {note.status === 'SIGNED' && (
                      <p>
                        Nota firmada el{' '}
                        {new Date(
                          note.signedAt!
                        ).toLocaleString('es-BO')}.
                        El contenido original es inmutable;
                        las correcciones se registran mediante
                        adenda.
                      </p>
                    )}
                  </form>
                ) : (
                  <p>
                    {readOnly
                      ? 'No se ha registrado una nota en esta cita. Las notas firmadas previas aparecen en Historial.'
                      : 'Inicia la consulta para registrar su nota.'}
                  </p>
                )}
              </section>
            )}

            {/* TRATAMIENTOS: HISTORIAL COMPARTIDO */}
            {tab === 'Plan de tratamiento' &&
              readOnly && (
                <section className="card">
                  <SharedClinicalHistory
                    key={data.patient.id}
                    patientId={data.patient.id}
                    treatmentsOnly
                  />
                </section>
              )}

            {/* TRATAMIENTOS: CONSULTA ACTUAL */}
            {tab === 'Plan de tratamiento' &&
              !readOnly && (
                <section className="card">
                  <h2>Plan de tratamiento</h2>

                  {!data.encounter ? (
                    <p>Inicia una consulta.</p>
                  ) : !plan ? (
                    <form
                      onSubmit={e => {
                        e.preventDefault();

                        const form = new FormData(
                          e.currentTarget
                        );

                        void action.run(() =>
                          write('/plan', 'POST', {
                            title: form.get('title')
                          })
                        );
                      }}
                    >
                      <label>
                        Título del plan
                        <input
                          name="title"
                          required
                          maxLength={200}
                        />
                      </label>

                      <button
                        className="primary-action"
                        disabled={
                          action.busy ||
                          !can('treatments.create')
                        }
                      >
                        Crear plan
                      </button>
                    </form>
                  ) : (
                    <>
                      <h3>{plan.title}</h3>
                      <p>Estado: {plan.status}</p>

                      <ul className="clinical-procedures">
                        {plan.items.map(x => (
                          <li key={x.id}>
                            <strong>
                              {x.procedureName}
                            </strong>{' '}
                            {x.toothNumber &&
                              `· Pieza ${x.toothNumber}`}{' '}
                            {x.toothSurface}
                            {' · '}
                            {x.quantity} ×{' '}
                            {money(x.unitPrice)}
                            {' · '}
                            {x.status}
                          </li>
                        ))}
                      </ul>

                      <p>
                        <strong>
                          Total estimado: {money(plan.total)}
                        </strong>
                      </p>

                      {['DRAFT', 'PROPOSED'].includes(
                        plan.status
                      ) &&
                        can('treatments.update') && (
                          <form
                            onSubmit={e => {
                              e.preventDefault();

                              const f = new FormData(
                                e.currentTarget
                              );

                              const form = e.currentTarget;

                              void action.run(async () => {
                                await write(
                                  '/plan/items',
                                  'POST',
                                  {
                                    procedureName:
                                      f.get('procedureName'),
                                    description:
                                      f.get('description') ||
                                      null,
                                    toothNumber:
                                      f.get('toothNumber')
                                        ? Number(
                                            f.get('toothNumber')
                                          )
                                        : null,
                                    toothSurface:
                                      f.get('toothSurface') ||
                                      null,
                                    unitPrice: Number(
                                      f.get('unitPrice')
                                    ),
                                    quantity: Number(
                                      f.get('quantity')
                                    ),
                                    displayOrder:
                                      plan.items.length
                                  }
                                );

                                form.reset();
                              });
                            }}
                          >
                            <h3>Agregar procedimiento</h3>

                            <fieldset disabled={action.busy}>
                              <div className="clinical-fields">
                                <label>
                                  Procedimiento
                                  <input
                                    name="procedureName"
                                    required
                                    maxLength={200}
                                  />
                                </label>

                                <label>
                                  Descripción
                                  <input
                                    name="description"
                                    maxLength={8000}
                                  />
                                </label>

                                <label>
                                  Pieza dental (FDI)
                                  <input
                                    type="number"
                                    name="toothNumber"
                                  />
                                </label>

                                <label>
                                  Superficie
                                  <input
                                    name="toothSurface"
                                    maxLength={100}
                                  />
                                </label>

                                <label>
                                  Precio unitario (Bs)
                                  <input
                                    type="number"
                                    name="unitPrice"
                                    min={0}
                                    max={9999999999.99}
                                    step="0.01"
                                    required
                                  />
                                </label>

                                <label>
                                  Cantidad
                                  <input
                                    type="number"
                                    name="quantity"
                                    min={1}
                                    max={10000}
                                    defaultValue={1}
                                    required
                                  />
                                </label>
                              </div>

                              <button className="primary-action">
                                Agregar procedimiento
                              </button>
                            </fieldset>
                          </form>
                        )}

                      {can('treatments.update') && (
                        <div className="actions">
                          {(
                            {
                              DRAFT: [
                                ['PROPOSED', 'Proponer plan'],
                                ['CANCELLED', 'Cancelar propuesta']
                              ],
                              PROPOSED: [
                                ['ACCEPTED', 'Aceptar plan'],
                                ['CANCELLED', 'Cancelar propuesta']
                              ],
                              ACCEPTED: [
                                ['IN_PROGRESS', 'Comenzar tratamiento']
                              ],
                              IN_PROGRESS: [
                                ['COMPLETED', 'Completar tratamiento']
                              ]
                            } as Record<string, string[][]>
                          )[plan.status]?.map(
                            ([status, text]) => (
                              <button
                                key={status}
                                disabled={action.busy}
                                onClick={() =>
                                  void action.run(() =>
                                    write('/plan/status', 'PATCH', {
                                      status
                                    })
                                  )
                                }
                              >
                                {text}
                              </button>
                            )
                          )}
                        </div>
                      )}

                      {plan.finance ? (
                        <section className="clinical-finance">
                          <h3>Cuenta financiera</h3>

                          <p>
                            Total acordado:{' '}
                            {money(plan.finance.agreedTotal)}
                          </p>

                          <p>
                            Total pagado:{' '}
                            {money(plan.finance.paidTotal)}
                          </p>

                          <p>
                            <strong>
                              Saldo pendiente:{' '}
                              {money(
                                plan.finance.pendingBalance
                              )}
                            </strong>
                          </p>

                          <p>
                            {plan.finance.paymentStatus === 'PAID'
                              ? 'Pagado'
                              : 'Pendiente'}
                          </p>

                          <ul>
                            {plan.finance.payments.map(x => (
                              <li key={x.id}>
                                {new Date(
                                  x.paidAt
                                ).toLocaleString('es-BO')}
                                {' · '}
                                {money(x.amount)}
                                {' · '}
                                {x.paymentMethod}
                              </li>
                            ))}
                          </ul>

                          {can('payments.create') &&
                            plan.finance.pendingBalance >
                              0 && (
                              <form
                                onChange={() => {
                                  paymentKey.current =
                                    crypto.randomUUID();
                                }}
                                onSubmit={e => {
                                  e.preventDefault();

                                  const f = new FormData(
                                    e.currentTarget
                                  );

                                  void action.run(
                                    async () => {
                                      await write(
                                        '/payments',
                                        'POST',
                                        {
                                          idempotencyKey:
                                            paymentKey.current,
                                          amount: Number(
                                            f.get('amount')
                                          ),
                                          paymentMethod:
                                            f.get('paymentMethod') ||
                                            null,
                                          reference:
                                            f.get('reference') ||
                                            null,
                                          notes: null
                                        }
                                      );

                                      paymentKey.current =
                                        crypto.randomUUID();
                                    },
                                    'Pago registrado.'
                                  );
                                }}
                              >
                                <fieldset
                                  disabled={action.busy}
                                >
                                  <label>
                                    Abono (Bs)
                                    <input
                                      name="amount"
                                      type="number"
                                      min="0.01"
                                      max={
                                        plan.finance.pendingBalance
                                      }
                                      step="0.01"
                                      required
                                    />
                                  </label>

                                  <label>
                                    Método de pago
                                    <input
                                      name="paymentMethod"
                                      maxLength={200}
                                    />
                                  </label>

                                  <label>
                                    Referencia
                                    <input
                                      name="reference"
                                      maxLength={200}
                                    />
                                  </label>

                                  <button className="primary-action">
                                    Registrar pago
                                  </button>
                                </fieldset>
                              </form>
                            )}
                        </section>
                      ) : (
                        <p>
                          La cuenta se habilita al aceptar
                          el plan. Su consulta requiere
                          permiso financiero.
                        </p>
                      )}
                    </>
                  )}
                </section>
              )}

            {/* HISTORIAL CLÍNICO COMPLETO */}
            {tab === 'Historial' && (
              <section className="card">
                <h2>Historia médica y clínica</h2>

                {can('clinical_history.view') && (
                  <ClinicalDocumentActions
                    key={data.patient.id + contextUrl}
                    patientId={data.patient.id}
                  />
                )}

                {can('clinical_history.view') && (
                  <SharedClinicalHistory
                    key={data.patient.id}
                    patientId={data.patient.id}
                  />
                )}

                {historyLoading && (
                  <p role="status">
                    Cargando historial…
                  </p>
                )}

                {history &&
                  !historyLoading && (
                    <>
                      <h3>Versiones de antecedentes</h3>

                      {history.medicalReviews.length ? (
                        history.medicalReviews.map(r => (
                          <details key={r.id}>
                            <summary>
                              {new Date(
                                r.reviewedAt
                              ).toLocaleString('es-BO')}
                              {' · '}
                              {r.stateReviewId
                                ? 'Revisión sin cambios'
                                : 'Nueva versión'}
                            </summary>

                            <MedicalSummary review={r} />
                          </details>
                        ))
                      ) : (
                        <p>
                          Antecedentes médicos aún no
                          registrados.
                        </p>
                      )}

                      <h3>Línea de tiempo</h3>

                      <ol className="clinical-timeline">
                        {history.events.map(x => (
                          <li key={`${x.type}-${x.id}`}>
                            <time>
                              {new Date(
                                x.at
                              ).toLocaleString('es-BO')}
                            </time>

                            <span className="badge">
                              {(
                                {
                                  medical: 'Antecedentes',
                                  treatment: 'Tratamiento',
                                  session: 'Sesión',
                                  soap: 'Nota clínica',
                                  plan: 'Plan',
                                  procedure: 'Procedimiento',
                                  payment: 'Pago'
                                } as Record<string, string>
                              )[x.type]}
                            </span>

                            <strong>{x.title}</strong>

                            {x.content && (
                              <p>{x.content}</p>
                            )}
                          </li>
                        ))}
                      </ol>
                    </>
                  )}
              </section>
            )}
          </>
        )}
      </div>
    </AdminLayout>
  );
}
  