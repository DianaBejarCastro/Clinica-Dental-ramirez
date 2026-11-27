import ChargesPanel from './ChargesPanel';
import { PageTitle } from '../admin/shared';
import { documentLabel } from '../../components/IdentityDocumentFields';
import {useEffect,useRef,useState} from 'react';
import AdminLayout from '../../layouts/AdminLayout';
import PatientAutocomplete,{type PatientSelection} from '../admin/patients/PatientAutocomplete';
import {api} from '../../services/api';
import './cashier.css';
export interface Treatment {treatmentPlanId:string;treatmentEpisodeId:string;patientProfileId:string;patientName:string;patientDocumentNumber:string|null;documentType?:string|null;documentCountryCode?:string|null;patientPhone:string|null;patientAge:number|null;treatmentTitle:string;doctorName:string;startedAt:string;agreedTotal:number;paidTotal:number;pendingBalance:number;paymentStatus:string}
export interface Payment {id:string;treatmentPlanId:string;treatmentTitle:string;doctorName:string;amount:number;paidAt:string;paymentMethod:string|null;reference:string|null;notes:string|null;recordedByName:string;status:string}
interface Detail {treatment:Treatment;procedures:{procedureName:string;unitPrice:number;quantity:number;subtotal:number;status:string}[];payments:Payment[]}
const money=(n:number)=>new Intl.NumberFormat('es-BO',{minimumFractionDigits:2,maximumFractionDigits:2}).format(n)+' Bs';
const methods:Record<string,string>={CASH:'Efectivo',TRANSFER:'Transferencia',CARD:'Tarjeta',QR:'QR',OTHER:'Otro'};
function PaymentHistory({items}:{items:Payment[]}){
 return items.length?<div className="cashier-table"><table><thead><tr>{['Fecha / Hora','Tratamiento','Importe','Método','Referencia','Registrado por','Estado'].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{items.map(p=><tr key={p.id}><td data-label="Fecha / Hora" className="cashier-date">{new Date(p.paidAt).toLocaleDateString('es-BO')}<small>{new Date(p.paidAt).toLocaleTimeString('es-BO',{hour:'2-digit',minute:'2-digit'})}</small></td><td data-label="Tratamiento">{p.treatmentTitle}</td><td data-label="Importe" className="cashier-money">{money(p.amount)}</td><td data-label="Método">{methods[p.paymentMethod??'']??p.paymentMethod??'—'}</td><td data-label="Referencia">{p.reference||'—'}</td><td data-label="Registrado por">{p.recordedByName}</td><td data-label="Estado"><span className="badge active">{p.status==='PAID'?'Pagado':p.status}</span></td></tr>)}</tbody></table></div>:<p className="muted">No hay pagos registrados.</p>;
}
export default function CashierPayments(){
 const [patient,setPatient]=useState<PatientSelection|null>(null),[treatments,setTreatments]=useState<Treatment[]>([]),[history,setHistory]=useState<Payment[]>([]),[selected,setSelected]=useState(''),[detail,setDetail]=useState<Detail|null>(null),[loading,setLoading]=useState(false),[detailLoading,setDetailLoading]=useState(false),[error,setError]=useState('');
 const generation=useRef(0),detailGeneration=useRef(0);
 useEffect(()=>{const version=++generation.current;++detailGeneration.current;setTreatments([]);setHistory([]);setSelected('');setDetail(null);setDetailLoading(false);setError('');setLoading(!!patient);if(!patient)return;
  Promise.all([api<Treatment[]>(`/api/cashier/patients/${patient.patientId}/treatments`),api<Payment[]>(`/api/cashier/patients/${patient.patientId}/payments`)]).then(([ts,ps])=>{if(version===generation.current){setTreatments(ts);setHistory(ps);}}).catch(e=>{if(version===generation.current)setError(e.message);}).finally(()=>{if(version===generation.current)setLoading(false);});return()=>{generation.current++;};
 },[patient?.patientId]);
 useEffect(()=>{const version=++detailGeneration.current;setDetail(null);setDetailLoading(!!selected);setError('');if(!selected)return;api<Detail>(`/api/cashier/treatments/${selected}`).then(d=>{if(version===detailGeneration.current)setDetail(d);}).catch(e=>{if(version===detailGeneration.current)setError(e.message);}).finally(()=>{if(version===detailGeneration.current)setDetailLoading(false);});return()=>{detailGeneration.current++;};},[selected]);


 const [filter,setFilter]=useState('all');
 const totals=treatments.reduce((sum,x)=>({total:sum.total+Math.round(x.agreedTotal*100),paid:sum.paid+Math.round(x.paidTotal*100),pending:sum.pending+Math.round(x.pendingBalance*100)}),{total:0,paid:0,pending:0});
 const info=treatments[0];
 const visible=treatments.filter(x=>filter==='all'||(filter==='pending'?x.pendingBalance>0:x.paymentStatus==='PAID'));
 return <AdminLayout path="/cashier/payments" cashierPortal><div className="cashier-payments"><PageTitle page="/cashier/payments"/><section className="card"><PatientAutocomplete searchEndpoint="/api/cashier/patients/search" onChange={setPatient}/></section>{error&&<p role="alert" className="error">{error}</p>}
 {loading&&<p role="status">Cargando tratamientos…</p>}
 {patient&&!loading&&!error&&<>
 <ChargesPanel key={patient.patientId} patientId={patient.patientId} patientName={`${patient.firstName} ${patient.lastName}`}/>
 <div className="cashier-header"><section className="card cashier-patient"><span className="cashier-initials" aria-hidden="true">{patient.firstName[0]}{patient.lastName[0]}</span><div><h2>{patient.firstName} {patient.lastName}</h2><p>Documento: {documentLabel({...patient})} · Edad: {info?.patientAge??'—'}</p><p>Teléfono: {patient.phone||info?.patientPhone||'—'}</p>{patient.email&&<p>{patient.email}</p>}</div></section>
 <dl className="cashier-totals">{[['Costo total',money(totals.total/100)],['Total pagado',money(totals.paid/100)],['Saldo pendiente',money(totals.pending/100)],['N.º de tratamientos',treatments.length]].map(([name,value])=><div key={name}><dt>{name}</dt><dd>{value}</dd></div>)}</dl></div>
 <div className="cashier-finance-layout">
 <section className="card cashier-treatments"><h2>Tratamientos del paciente</h2><div className="cashier-filters" role="group" aria-label="Filtrar tratamientos">{[['all','Todos',treatments.length],['pending','Pendientes',treatments.filter(x=>x.pendingBalance>0).length],['paid','Pagados',treatments.filter(x=>x.paymentStatus==='PAID').length]].map(([value,name,count])=><button key={value} className="secondary" aria-pressed={filter===value} onClick={()=>setFilter(String(value))}>{name} ({count})</button>)}</div>
 {visible.length?<div className="cashier-table"><table><thead><tr>{['Fecha','Tratamiento','Doctor','Costo','Pagado','Saldo','Estado'].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{visible.map(x=><tr key={x.treatmentPlanId} className={selected===x.treatmentPlanId?'cashier-selected':''} onClick={()=>setSelected(x.treatmentPlanId)}><td data-label="Fecha" className="cashier-date">{new Date(x.startedAt).toLocaleDateString('es-BO')}</td><td data-label="Tratamiento"><button className="secondary" aria-pressed={selected===x.treatmentPlanId} onClick={()=>setSelected(x.treatmentPlanId)}>{x.treatmentTitle}</button></td><td data-label="Doctor">{x.doctorName}</td><td data-label="Costo" className="cashier-money">{money(x.agreedTotal)}</td><td data-label="Pagado" className="cashier-money">{money(x.paidTotal)}</td><td data-label="Saldo" className="cashier-balance cashier-money">{money(x.pendingBalance)}</td><td data-label="Estado"><span className="badge">{x.paymentStatus==='PAID'?'Pagado':'Pendiente'}</span></td></tr>)}</tbody></table></div>:<p>No hay tratamientos con cuenta financiera para este filtro.</p>}
 {detail&&<details className="cashier-procedures"><summary>Procedimientos · solo lectura</summary><h3>Procedimientos · solo lectura</h3><div className="cashier-table"><table><thead><tr><th>Procedimiento</th><th>Precio</th><th>Cantidad</th><th>Subtotal</th><th>Estado</th></tr></thead><tbody>{detail.procedures.map((p,i)=><tr key={i}><td data-label="Procedimiento">{p.procedureName}</td><td data-label="Precio">{money(p.unitPrice)}</td><td data-label="Cantidad">{p.quantity}</td><td data-label="Subtotal">{money(p.subtotal)}</td><td data-label="Estado">{p.status}</td></tr>)}</tbody></table></div></details>}
 </section>
 <div className="cashier-payment-side"><section className="card"><label>Tratamiento para cobrar<select value={selected} onChange={e=>setSelected(e.target.value)}><option value="">Selecciona un tratamiento</option>{treatments.map(x=><option key={x.treatmentPlanId} value={x.treatmentPlanId}>{x.treatmentTitle} · Saldo: {money(x.pendingBalance)}</option>)}</select></label>{!selected&&<p className="muted">Selecciona un tratamiento para registrar un pago.</p>}
 {detailLoading&&<p role="status">Cargando cuenta…</p>}<p>Registra abonos en ?Cobros y abonos?. Los movimientos originales se conservan.</p></section>
 <section className="card cashier-summary"><h2>Resumen financiero</h2><dl><div><dt>Pagado</dt><dd>{money(totals.paid/100)}</dd></div><div><dt>Pendiente</dt><dd>{money(totals.pending/100)}</dd></div><div><dt>Total</dt><dd>{money(totals.total/100)}</dd></div></dl></section></div>
 <section className="card cashier-history"><h2>Historial de pagos del paciente</h2><PaymentHistory items={history}/></section>
 </div></>}
 </div></AdminLayout>;
}
