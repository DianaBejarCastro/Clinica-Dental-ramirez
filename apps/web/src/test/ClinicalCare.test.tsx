import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import ClinicalConsultation from '../modules/doctor/clinical/ClinicalConsultation';
import MedicalReview,{ initialReview } from '../modules/doctor/clinical/MedicalReview';
import type { Context, Review } from '../modules/doctor/clinical/types';
import { getSession, setSession } from '../services/api';
import { useState } from 'react';
vi.mock('../modules/auth/AuthProvider',()=>({useAuth:()=>({session:getSession(),loading:false})}));

const permissions=['clinical_history.view','clinical_history.create','clinical_history.update','treatments.view','treatments.create','treatments.update','payments.view','payments.create'];
const anamnesis={chiefComplaint:'Dolor previo',painSince:'Dos días',isPainConstant:null,coldSensitivity:true,heatSensitivity:null,painWhenChewing:true,wakesFromPain:false,painMedicationTaken:null,painIntensity:5,initialObservations:null};
const review:Review={id:'review',stateReviewId:null,reviewedAt:'2026-10-14T12:00:00Z',noKnownAllergies:false,notes:null,allergies:[{name:'Penicilina',reaction:'Urticaria',severity:null,isCurrentlyActive:true}],conditions:[{conditionName:'Asma',details:null,isCurrentlyActive:true}],medications:[{medicationName:'Medicina',dose:'10 mg',frequency:'Diaria',reason:null,isCurrentlyActive:true}]};
let data:Context, fail=false, pending=false;
const mock=vi.fn(async(input:RequestInfo|URL,init?:RequestInit)=>{
 const url=String(input);
 if(url.endsWith('/admission-options'))return new Response(JSON.stringify({doctors:[]}));
 if(url.endsWith('/history'))return new Response(JSON.stringify({medicalReviews:[review],episodes:data.episodes,events:[{id:'2',type:'soap',at:'2026-10-15T12:00:00Z',title:'SOAP firmado',content:'Nota de segunda visita'},{id:'1',type:'treatment',at:'2026-10-14T12:00:00Z',title:'Tratamiento inicial',content:'OPEN'}]}));
 if(url.endsWith('/admission')&&init?.method==='PUT')return new Response(JSON.stringify(data.admission??{id:'admission',patientProfileId:'patient',status:'DRAFT',draft:true}),{status:200});
 if(!url.includes('/clinical'))return new Response('',{status:404});
 if(pending)return new Promise<Response>(()=>{});
 if(fail)return new Response(JSON.stringify({title:'La nota cambió. Recarga antes de guardar.'}),{status:409});
 if(init?.method&&init.method!=='GET')return new Response(null,{status:204});
 return new Response(JSON.stringify(data));
});
beforeEach(()=>{fail=false;pending=false;mock.mockClear();vi.stubGlobal('fetch',mock);setSession({accessToken:'token',expiresAt:'2099-01-01',user:{id:'doctor',firstName:'Doctor',lastName:'Prueba',email:'doctor@test.example',roles:['DOCTOR'],permissions:[...permissions]}});data={patient:{id:'patient',firstName:'Ana',lastName:'Prueba',age:36,gender:'F',documentNumber:'TEST-123',phone:'70000000',email:'patient@test.example'},appointment:{id:'a',date:'2026-10-14',startTime:'09:00:00',endTime:'09:30:00',reason:'Dolor dental',center:'Central',status:'CONFIRMED'},encounter:null,episodes:[],latestReview:null,plan:null};});
afterEach(()=>{cleanup();setSession(null);vi.unstubAllGlobals();});
async function ready(){render(<ClinicalConsultation appointmentId="a"/>);await screen.findByText('Ana Prueba');}
function encounter(){data.encounter={id:'encounter',treatmentEpisodeId:'episode',status:'OPEN',startedAt:'2026-10-14T12:00:00Z',soap:{id:'soap',subjective:'',objective:'',assessment:'',plan:'',status:'DRAFT',revision:0,signedAt:null,signedByUserId:null}};data.episodes=[{id:'episode',title:'Tratamiento',status:'OPEN',startedAt:'2026-10-14T12:00:00Z',anamnesis,anamnesisRecordedAt:'2026-10-14T12:00:00Z'}];}
function plan(finance=false){encounter();data.plan={id:'plan',title:'Plan clínico',status:finance?'ACCEPTED':'DRAFT',total:1000,items:[{id:'item',procedureName:'Endodoncia',description:null,toothNumber:46,toothSurface:null,unitPrice:250,quantity:4,status:'PROPOSED',displayOrder:0}],finance:finance?{id:'account',agreedTotal:1000,paidTotal:300,pendingBalance:700,paymentStatus:'PENDING',payments:[{id:'payment',amount:300,paidAt:'2026-10-14T12:00:00Z',paymentMethod:'Efectivo',reference:null}]}:null};}
function body(suffix:string){const call=mock.mock.calls.find(([url,init])=>String(url).endsWith(suffix)&&init?.method!=='GET'&&init?.body);return call?JSON.parse(String(call[1]!.body)):null;}
it('shows patient identity appointment and initial anamnesis without inventing allergies',async()=>{await ready();for(const text of ['36 años','CI · TEST-123','70000000','patient@test.example','Dolor dental','Antecedentes médicos aún no registrados.'])expect(screen.getByText(text)).toBeTruthy();expect((screen.getByLabelText('¿Qué le molesta?') as HTMLTextAreaElement).required).toBe(true);expect(screen.queryByText(/Sin alergias conocidas/)).toBeNull();});
it('creates episode with initial anamnesis and explicit review',async()=>{await ready();fireEvent.change(screen.getByLabelText('Título del tratamiento'),{target:{value:'Endodoncia'}});fireEvent.change(screen.getByLabelText('¿Qué le molesta?'),{target:{value:'Dolor'}});fireEvent.change(screen.getByLabelText('¿Desde cuándo presenta dolor?'),{target:{value:'Dos días'}});await userEvent.click(screen.getByRole('button',{name:'Iniciar consulta'}));await waitFor(()=>expect(body('/start')).toMatchObject({title:'Endodoncia',treatmentEpisodeId:null,anamnesis:{chiefComplaint:'Dolor',painSince:'Dos días',painIntensity:null},review:{noKnownAllergies:false,allergies:[]}}));});
it('existing episode shows reference instead of asking initial questions again',async()=>{encounter();data.encounter=null;data.latestReview=review;await ready();await userEvent.selectOptions(screen.getByLabelText('Tratamiento'),'episode');expect(screen.getByText('Dolor previo')).toBeTruthy();expect(screen.queryByLabelText('¿Qué le molesta?')).toBeNull();await userEvent.click(screen.getByRole('button',{name:'Iniciar consulta'}));await waitFor(()=>expect(body('/start')).toMatchObject({treatmentEpisodeId:'episode',anamnesis:null,review:{noChanges:true,expectedReviewId:'review'}}));});
it('medical summary includes active allergy condition and medicine',async()=>{encounter();data.latestReview=review;await ready();for(const value of ['Penicilina','Asma','Medicina'])expect(screen.getAllByText(new RegExp(value))[0]).toBeTruthy();});
it('updating medical history sends new normalized entries',async()=>{encounter();data.latestReview=review;await ready();await userEvent.click(screen.getByRole('button',{name:'Antecedentes médicos'}));await userEvent.click(screen.getByRole('radio',{name:'Actualizar antecedentes'}));fireEvent.change(screen.getByLabelText('Alergia 1'),{target:{value:'Látex'}});await userEvent.click(screen.getByRole('button',{name:'Guardar revisión'}));await waitFor(()=>expect(body('/medical-history')).toMatchObject({expectedReviewId:'review',noChanges:false,allergies:[{name:'Látex'}],conditions:[{conditionName:'Asma'}],medications:[{medicationName:'Medicina'}]}));});
it('switching review modes repeatedly preserves latest recorded entries',async()=>{function Harness(){const[value,setValue]=useState(initialReview(review));return <MedicalReview latest={review} value={value} onChange={setValue}/>;}render(<Harness/>);for(let i=0;i<2;i++){await userEvent.click(screen.getByRole('radio',{name:'Actualizar antecedentes'}));expect((screen.getByLabelText('Alergia 1') as HTMLInputElement).value).toBe('Penicilina');await userEvent.click(screen.getByRole('radio',{name:'Sin cambios'}));}});
it('adds allergy disease and medication fields',async()=>{await ready();for(const name of ['Agregar alergias','Agregar enfermedades','Agregar medicamentos'])await userEvent.click(screen.getByRole('button',{name}));for(const name of ['Alergia 1','Enfermedad 1','Medicamento 1'])expect((screen.getByLabelText(name) as HTMLInputElement).required).toBe(true);});
it('saves SOAP draft with revision',async()=>{encounter();await ready();await userEvent.click(screen.getByRole('button',{name:'Nota clínica'}));fireEvent.change(screen.getByLabelText('S — Subjetivo'),{target:{value:'Síntomas'}});await userEvent.click(screen.getByRole('button',{name:'Guardar borrador'}));await waitFor(()=>expect(body('/soap')).toMatchObject({subjective:'Síntomas',revision:0,sign:false}));for(const name of ['O — Objetivo','A — Evaluación','P — Plan'])expect(screen.getByLabelText(name)).toBeTruthy();});
it('signs note explicitly',async()=>{encounter();await ready();await userEvent.click(screen.getByRole('button',{name:'Nota clínica'}));for(const name of ['S — Subjetivo','O — Objetivo','A — Evaluación','P — Plan'])fireEvent.change(screen.getByLabelText(name),{target:{value:'Texto clínico'}});await userEvent.click(screen.getByRole('button',{name:'Firmar nota'}));await waitFor(()=>expect(body('/soap')?.sign).toBe(true));});
it('signed SOAP cannot be edited',async()=>{encounter();data.encounter!.soap.status='SIGNED';data.encounter!.soap.signedAt='2026-10-14T12:00:00Z';await ready();await userEvent.click(screen.getByRole('button',{name:'Nota clínica'}));expect(screen.getByText(/contenido original es inmutable/)).toBeTruthy();expect(screen.queryByRole('button',{name:'Guardar borrador'})).toBeNull();expect(screen.getByLabelText('S — Subjetivo').closest('fieldset')?.disabled).toBe(true);});
it('creates treatment plan',async()=>{encounter();await ready();await userEvent.click(screen.getByRole('button',{name:'Plan de tratamiento'}));fireEvent.change(screen.getByLabelText('Título del plan'),{target:{value:'Plan nuevo'}});await userEvent.click(screen.getByRole('button',{name:'Crear plan'}));await waitFor(()=>expect(body('/plan')).toEqual({title:'Plan nuevo'}));});
it('shows snapshot prices total and adds procedure',async()=>{plan();await ready();await userEvent.click(screen.getByRole('button',{name:'Plan de tratamiento'}));expect(screen.getByText('Endodoncia')).toBeTruthy();expect(screen.getByText(/Total estimado:/).textContent).toContain('1');fireEvent.change(screen.getByLabelText('Procedimiento'),{target:{value:'Restauración'}});fireEvent.change(screen.getByLabelText('Precio unitario (Bs)'),{target:{value:'125.50'}});await userEvent.click(screen.getByRole('button',{name:'Agregar procedimiento'}));await waitFor(()=>expect(body('/plan/items')).toMatchObject({procedureName:'Restauración',unitPrice:125.5,quantity:1}));});
it('records payment with idempotency key and displays balance',async()=>{plan(true);await ready();await userEvent.click(screen.getByRole('button',{name:'Plan de tratamiento'}));expect(screen.getByText(/Saldo pendiente:/).textContent).toContain('700');fireEvent.change(screen.getByLabelText('Abono (Bs)'),{target:{value:'300'}});await userEvent.click(screen.getByRole('button',{name:'Registrar pago'}));await waitFor(()=>expect(body('/payments')).toMatchObject({amount:300,idempotencyKey:expect.any(String)}));});
it('paid account shows zero balance without payment input',async()=>{plan(true);Object.assign(data.plan!.finance!,{paidTotal:1000,pendingBalance:0,paymentStatus:'PAID'});await ready();await userEvent.click(screen.getByRole('button',{name:'Plan de tratamiento'}));expect(screen.getByText('Pagado')).toBeTruthy();expect(screen.queryByLabelText('Abono (Bs)')).toBeNull();});
it('history preserves chronological typed events and previous review',async()=>{encounter();await ready();await userEvent.click(screen.getByRole('button',{name:'Historial'}));await screen.findByText('SOAP firmado');const items=document.querySelectorAll('.clinical-timeline li');expect(items[0].textContent).toContain('SOAP firmado');expect(items[1].textContent).toContain('Tratamiento inicial');expect(screen.getByText(/Nueva versión/)).toBeTruthy();});
it('shows loading without a blank editable form',async()=>{pending=true;render(<ClinicalConsultation appointmentId="a"/>);expect(screen.getByRole('status').textContent).toBe('Cargando consulta…');expect(screen.queryByLabelText('Tratamiento')).toBeNull();});
it('shows controlled server conflicts',async()=>{await ready();fail=true;fireEvent.change(screen.getByLabelText('Título del tratamiento'),{target:{value:'Plan'}});fireEvent.change(screen.getByLabelText('¿Qué le molesta?'),{target:{value:'Dolor'}});fireEvent.change(screen.getByLabelText('¿Desde cuándo presenta dolor?'),{target:{value:'Hoy'}});await userEvent.click(screen.getByRole('button',{name:'Iniciar consulta'}));expect((await screen.findByRole('alert')).textContent).toContain('La nota cambió');});
it('cannot start with a disallowed appointment status',async()=>{data.appointment.status='CANCELLED';await ready();expect((screen.getByRole('button',{name:'Iniciar consulta'}) as HTMLButtonElement).disabled).toBe(true);});
it.each([0,10])('submits selected pain intensity %i as a number',async(value)=>{await ready();fireEvent.change(screen.getByLabelText('Título del tratamiento'),{target:{value:'Tratamiento'}});fireEvent.change(screen.getByLabelText('¿Qué le molesta?'),{target:{value:'Motivo'}});fireEvent.change(screen.getByLabelText('¿Desde cuándo presenta dolor?'),{target:{value:'Hoy'}});await userEvent.click(screen.getByRole('radio',{name:String(value)}));await userEvent.click(screen.getByRole('button',{name:'Iniciar consulta'}));await waitFor(()=>expect(body('/start')?.anamnesis.painIntensity).toBe(value));});
it('financial write controls require permission',async()=>{plan(true);getSession()!.user.permissions=getSession()!.user.permissions.filter(x=>x!=='payments.create');await ready();await userEvent.click(screen.getByRole('button',{name:'Plan de tratamiento'}));expect(screen.queryByRole('button',{name:'Registrar pago'})).toBeNull();expect(screen.getByText(/Saldo pendiente:/)).toBeTruthy();});
it('hides treatment section without its permission',async()=>{getSession()!.user.permissions=['clinical_history.view'];await ready();expect(screen.queryByRole('button',{name:'Plan de tratamiento'})).toBeNull();expect(screen.getByLabelText('Tratamiento').closest('fieldset')?.disabled).toBe(true);});

it('includes odontogram between medical history and SOAP',async()=>{await ready();const labels=[...screen.getByRole('navigation',{name:'Secciones de consulta'}).querySelectorAll('button')].map(b=>b.textContent);expect(labels.indexOf('Odontograma')).toBe(labels.indexOf('Antecedentes médicos')+1);expect(labels.indexOf('Periodontograma')).toBe(labels.indexOf('Odontograma')+1);expect(labels.indexOf('Nota clínica')).toBe(labels.indexOf('Periodontograma')+1);});

it('saves admission draft with PUT and preserves DRAFT status',async()=>{
 await ready();await userEvent.click(screen.getByRole('button',{name:'Ficha del paciente'}));
 await userEvent.click(screen.getByRole('button',{name:'Guardar borrador'}));
 await waitFor(()=>expect(body('/admission')).toMatchObject({firstName:'Ana',lastName:'Prueba',status:'DRAFT',draft:true}));
 expect(mock.mock.calls.some(([url,init])=>String(url).endsWith('/admission')&&init?.method==='PUT')).toBe(true);
});
it('patient admission is the first content and removes legacy patient and medical summary blocks',async()=>{
 render(<ClinicalConsultation patientId="patient"/>);
 expect(await screen.findByRole('heading',{name:'Ficha del paciente / Admisión'})).toBeTruthy();
 expect(screen.queryByText('Información del paciente')).toBeNull();
 expect(screen.queryByText('Información médica relevante')).toBeNull();
 expect(screen.queryByText('Última cita relacionada')).toBeNull();
 expect(screen.queryByRole('button',{name:/historial de antecedentes/i})).toBeNull();
 expect(screen.queryByRole('button',{name:'Consulta actual'})).toBeNull();
 expect(screen.queryByRole('button',{name:'Antecedentes médicos'})).toBeNull();
 await userEvent.click(screen.getByRole('button',{name:'Historial'}));
 expect(await screen.findByText('Nota de segunda visita')).toBeTruthy();
 await userEvent.click(screen.getByRole('button',{name:'Plan de tratamiento'}));
 expect(screen.queryByRole('button',{name:'Crear plan'})).toBeNull();
 expect(mock.mock.calls.every(([,init])=>!init?.method||init.method==='GET')).toBe(true);
 expect(mock.mock.calls.some(([url])=>String(url).includes('/api/doctor/me/patients/patient/clinical'))).toBe(true);
});
it('Siguiente en la admisión del paciente abre Odontograma',async()=>{
 render(<ClinicalConsultation patientId="patient"/>);
 await screen.findByRole('heading',{name:'Ficha del paciente / Admisión'});
 await userEvent.click(screen.getByRole('button',{name:'Siguiente'}));
 expect(screen.getByRole('button',{name:'Odontograma'}).getAttribute('aria-pressed')).toBe('true');
});
it('patient history handles rejected unrelated URLs without displaying patient data',async()=>{
 fail=true;render(<ClinicalConsultation patientId="unrelated"/>);
 expect(await screen.findByRole('alert')).toBeTruthy();expect(screen.queryByText('Ana Prueba')).toBeNull();
 expect(mock.mock.calls.some(([url])=>String(url).endsWith('/history'))).toBe(false);
});

it('read-only patient history cannot edit a draft clinical note',async()=>{
 data.encounter={id:'encounter',treatmentEpisodeId:'ep',status:'OPEN',startedAt:'2026-10-14T12:00:00Z',soap:{id:'note',subjective:'Existing note',objective:'O',assessment:'A',plan:'P',status:'DRAFT',revision:0,signedAt:null,signedByUserId:null}};
 render(<ClinicalConsultation patientId="patient"/>);await screen.findByRole('heading',{name:'Ficha del paciente / Admisión'});
 await userEvent.click(screen.getByRole('button',{name:'Historial'}));await screen.findByText('Nota de segunda visita');
 await userEvent.click(screen.getByRole('button',{name:'Nota clínica'}));
 expect((screen.getByLabelText('S — Subjetivo') as HTMLTextAreaElement).closest('fieldset')!.disabled).toBe(true);
 expect(screen.queryByRole('button',{name:'Guardar borrador'})).toBeNull();
 expect(screen.queryByRole('button',{name:'Firmar nota'})).toBeNull();
 await userEvent.click(screen.getByRole('button',{name:'Plan de tratamiento'}));
 expect(screen.queryByRole('button',{name:'Crear plan'})).toBeNull();
 expect(screen.queryByLabelText('Título del plan')).toBeNull();
});
