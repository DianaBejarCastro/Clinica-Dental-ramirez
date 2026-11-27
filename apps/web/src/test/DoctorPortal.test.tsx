import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import App from '../App';
import { setSession } from '../services/api';
const user={id:'doctor',firstName:'Juan',lastName:'Ramírez',email:'doctor@test.example',roles:['DOCTOR'],permissions:['patients.view']};
const session={accessToken:'token',expiresAt:'2099-01-01',user};
const item={appointmentId:'appointment',date:'2026-10-13',startTime:'08:00:00',endTime:'08:30:00',patient:{patientProfileId:'patient',firstName:'Andrea',lastName:'Bejar'},reason:'Limpieza dental',specialty:{id:'s',name:'Odontología'},center:{id:'c',name:'Central'},status:'CONFIRMED'};
let empty=false, failure=false, pending=false;
const mock=vi.fn(async(input:RequestInfo|URL)=>{const url=String(input);
 if(url.endsWith('/refresh'))return new Response(JSON.stringify(session));
 if(url.includes('/api/doctor/me/appointments')){if(pending)return new Promise<Response>(()=>{});if(failure)return new Response(JSON.stringify({title:'No hay perfil activo.'}),{status:403});const q=new URL(url).searchParams;const date=q.get('date')!;return new Response(JSON.stringify({from:q.get('view')==='week'?'2026-10-12':date,to:'2026-11-01',items:empty?[]:[{...item,date}]}));}
 return new Response('',{status:404});
});
const defaultMock=mock.getMockImplementation()!;
beforeEach(()=>{mock.mockReset();mock.mockImplementation(defaultMock);empty=false;failure=false;pending=false;user.roles=['DOCTOR'];user.permissions=['patients.view'];setSession(null);window.location.hash='/doctor/appointments';mock.mockClear();vi.stubGlobal('fetch',mock);});
afterEach(()=>{cleanup();setSession(null);vi.unstubAllGlobals();});
async function ready(){render(<App/>);await screen.findByText('Andrea Bejar');}
it('offers own consultation beside appointment details with clinical permissions',async()=>{user.permissions.push('clinical_history.view','clinical_history.create');await ready();expect(screen.getByRole('link',{name:'Iniciar consulta'}).getAttribute('href')).toBe('#/doctor/consultation?appointment=appointment');expect(screen.getByRole('button',{name:'Ver cita'})).toBeTruthy();});
it('does not offer consultation without clinical permission',async()=>{await ready();expect(screen.queryByRole('link',{name:'Iniciar consulta'})).toBeNull();});
it('doctor login/restoration opens own dashboard without administrative navigation',async()=>{window.location.hash='/login';render(<App/>);await screen.findByRole('navigation',{name:'Navegación principal'});await waitFor(()=>expect(window.location.hash).toBe('#/doctor/appointments'));expect(screen.getByRole('link',{name:'Mis citas'})).toBeTruthy();expect(screen.queryByRole('link',{name:'Usuarios'})).toBeNull();});
it('day displays patient reason specialty branch status and no doctor selector/column',async()=>{await ready();for(const text of ['Limpieza dental','Odontología','Central','08:00–08:30'])expect(screen.getByText(text)).toBeTruthy();expect(screen.queryByRole('columnheader',{name:'Doctor'})).toBeNull();expect(screen.queryByRole('combobox')).toBeNull();expect(screen.getByRole('heading',{name:'Resumen diario'})).toBeTruthy();expect(screen.getAllByText('Confirmada').length).toBe(2);});
it('week requests a bounded week and shows seven days',async()=>{await ready();fireEvent.change(screen.getByLabelText('Fecha'),{target:{value:'2026-10-13'}});await userEvent.click(screen.getByRole('button',{name:'Semana'}));await waitFor(()=>expect(mock.mock.calls.some(([url])=>String(url).includes('view=week'))).toBe(true));expect((await screen.findAllByRole('heading',{level:2})).length).toBe(7);});
it('month shows daily counts and selecting a day opens day view',async()=>{await ready();await userEvent.click(screen.getByRole('button',{name:'Mes'}));const calendar=await screen.findByLabelText('Calendario mensual');expect(within(calendar).getByText('1 citas')).toBeTruthy();await userEvent.click(within(calendar).getAllByRole('button')[0]);await screen.findByRole('heading',{name:'Resumen diario'});expect(screen.getByRole('button',{name:'Día'}).getAttribute('aria-pressed')).toBe('true');});
it('previous next and Today update the query',async()=>{await ready();fireEvent.change(screen.getByLabelText('Fecha'),{target:{value:'2026-10-13'}});await userEvent.click(screen.getByRole('button',{name:'Siguiente'}));expect((screen.getByLabelText('Fecha') as HTMLInputElement).value).toBe('2026-10-14');await userEvent.click(screen.getByRole('button',{name:'Anterior'}));expect((screen.getByLabelText('Fecha') as HTMLInputElement).value).toBe('2026-10-13');await userEvent.click(screen.getByRole('button',{name:'Hoy'}));const now=new Date();expect((screen.getByLabelText('Fecha') as HTMLInputElement).value).toBe(`${now.getFullYear()}-${String(now.getMonth()+1).padStart(2,'0')}-${String(now.getDate()).padStart(2,'0')}`);});
it('empty day',async()=>{empty=true;render(<App/>);expect(await screen.findByText('No tienes citas para esta fecha.')).toBeTruthy();});
it('controlled error hides old content',async()=>{failure=true;render(<App/>);expect((await screen.findByRole('alert')).textContent).toBe('No hay perfil activo.');expect(screen.queryByText('Andrea Bejar')).toBeNull();});
it('loading',async()=>{pending=true;render(<App/>);expect(await screen.findByText('Cargando citas…')).toBeTruthy();});
it('read-only detail with no admin actions',async()=>{await ready();await userEvent.click(screen.getByRole('button',{name:'Ver cita'}));expect(screen.getByRole('heading',{name:'Detalle de cita'})).toBeTruthy();for(const name of ['Eliminar','Editar','Cancelar cita'])expect(screen.queryByRole('button',{name})).toBeNull();await userEvent.click(screen.getByRole('button',{name:'Cerrar detalle'}));expect(screen.queryByRole('heading',{name:'Detalle de cita'})).toBeNull();});
it('compact calendar changes month without fetching unrelated data',async()=>{await ready();const calls=mock.mock.calls.length;await userEvent.click(screen.getByRole('button',{name:'Mes siguiente'}));expect(mock.mock.calls.length).toBe(calls);expect(screen.getByLabelText('Calendario compacto')).toBeTruthy();});
it('never sends userId or doctorId',async()=>{await ready();const calls=mock.mock.calls.filter(([url])=>String(url).includes('/api/doctor/'));expect(calls.length).toBeGreaterThan(0);for(const [url] of calls){expect(String(url)).not.toContain('doctorId');expect(String(url)).not.toContain('userId');}});
it('shares admin shell, logo, header, footer and only one active navigation item',async()=>{
  await ready();
  const navigation=screen.getByRole('navigation',{name:'Navegación principal'});
  expect(navigation.classList.contains('sidebar-navigation')).toBe(true);
  expect(within(navigation).getAllByRole('link')).toHaveLength(2);
  expect(within(navigation).getByRole('link',{name:'Mis citas'}).getAttribute('aria-current')).toBe('page');
  for(const name of ['Resumen','Administración','Clínica','Equipo médico','Atención','Usuarios','Pacientes','Horarios'])expect(within(navigation).queryByText(name)).toBeNull();
  expect(document.querySelector('.shell > aside .brand')).toBeTruthy();
  expect(document.querySelector('.brand img, .brand .brand-mark')).toBeTruthy();
  expect(screen.getByRole('heading',{name:'Mis citas',level:1})).toBeTruthy();
  expect(document.querySelector('.header-context')).toBeNull();
  expect(document.querySelector('.version')?.textContent).toBe('v0.3.0');
  const footer=document.querySelector('.account')!;
  expect(footer.textContent).toContain('Juan Ramírez');expect(footer.textContent).toContain('doctor@test.example');
  expect(footer.querySelectorAll('a')).toHaveLength(0);
  expect(document.querySelector('.doctor-portal')).toBeNull();
});
it('legacy doctor overview redirects to appointments',async()=>{window.location.hash='/doctor';await ready();await waitFor(()=>expect(window.location.hash).toBe('#/doctor/appointments'));expect(screen.queryByRole('link',{name:'Resumen'})).toBeNull();});
it('shared footer logs out normally',async()=>{await ready();mock.mockImplementationOnce(async()=>new Response(null,{status:204}));await userEvent.click(screen.getByRole('button',{name:'Cerrar sesión'}));expect(await screen.findByRole('button',{name:'Iniciar sesión'})).toBeTruthy();expect(mock.mock.calls.some(([url])=>String(url).endsWith('/logout'))).toBe(true);});
it('doctor portal keeps scoped navigation for users with additional roles',async()=>{user.roles=['DOCTOR','ADMINISTRATOR','PATIENT'];await ready();const nav=screen.getByRole('navigation',{name:'Navegación principal'});expect(within(nav).getAllByRole('link')).toHaveLength(2);expect(document.querySelector('.account a')).toBeNull();});
it('non-doctor cannot open portal',async()=>{user.roles=['ADMINISTRATOR'];render(<App/>);expect(await screen.findByText('Acceso restringido')).toBeTruthy();expect(mock.mock.calls.some(([url])=>String(url).includes('/api/doctor/'))).toBe(false);});
it('successful doctor login leaves an old administrative route for the doctor dashboard',async()=>{
  window.location.hash='/users';
  mock.mockImplementationOnce(async()=>new Response('',{status:401}));
  render(<App/>);await screen.findByRole('button',{name:'Iniciar sesión'});
  mock.mockImplementation(async(input)=>String(input).endsWith('/login')?new Response(JSON.stringify(session)):new Response(JSON.stringify({from:'2026-10-13',to:'2026-10-14',items:[]})));
  await userEvent.type(screen.getByLabelText('Email'),'doctor@test.example');await userEvent.type(screen.getByLabelText('Contraseña'),'test-password-example');
  await userEvent.click(screen.getByRole('button',{name:'Iniciar sesión'}));await waitFor(()=>expect(window.location.hash).toBe('#/doctor/appointments'));
  expect(await screen.findByRole('navigation',{name:'Navegación principal'})).toBeTruthy();
});

it('clinical card emphasizes patient and time with a primary consultation action',async()=>{
 user.permissions.push('clinical_history.view','clinical_history.create');await ready();
 const card=screen.getByRole('article');
 expect(card.querySelector('.doctor-appointment-patient strong')?.textContent).toBe('Andrea Bejar');
 expect(card.querySelector('.doctor-appointment-time strong')?.textContent).toBe('08:00–08:30');
 expect(within(card).getByText('Confirmada').classList.contains('badge')).toBe(true);
 expect(within(card).getByRole('link',{name:'Iniciar consulta'}).classList.contains('doctor-consultation-button')).toBe(true);
 expect(screen.getByLabelText('Calendario compacto')).toBeTruthy();
});
it('empty day retains calendar and all daily summary counts',async()=>{
 empty=true;render(<App/>);await screen.findByText('No tienes citas para esta fecha.');
 expect(screen.getByLabelText('Calendario compacto')).toBeTruthy();
 expect(screen.getByRole('heading',{name:'Resumen diario'})).toBeTruthy();
 expect([...document.querySelectorAll('.doctor-summary-row dd')].map(x=>x.textContent)).toEqual(['0','0','0','0','0','0']);
});
it.each(['COMPLETED','CANCELLED','NO_SHOW'])('does not offer consultation for %s',async(status)=>{
 user.permissions.push('clinical_history.view','clinical_history.create');
 mock.mockImplementation(async(input)=>{
  if(String(input).endsWith('/refresh'))return new Response(JSON.stringify(session));
  if(String(input).includes('/api/doctor/me/appointments'))return new Response(JSON.stringify({from:item.date,to:item.date,items:[{...item,status}]}));
  return new Response('',{status:404});
 });
 await ready();expect(screen.queryByRole('link',{name:'Iniciar consulta'})).toBeNull();
 expect(screen.getByRole('button',{name:'Ver cita'})).toBeTruthy();
});

it('renders multiple same-day appointments as separate cards',async()=>{
 mock.mockImplementation(async(input)=>{
  if(String(input).endsWith('/refresh'))return new Response(JSON.stringify(session));
  return new Response(JSON.stringify({from:item.date,to:item.date,items:[item,{...item,appointmentId:'second',startTime:'09:00:00',endTime:'10:00:00',patient:{...item.patient,firstName:'Maria'}}]}));
 });
 await ready();expect(screen.getAllByRole('article')).toHaveLength(2);
 expect(screen.getByText('Maria Bejar')).toBeTruthy();expect(screen.getByText('09:00–10:00')).toBeTruthy();
});
it('shows real selected-day KPI counts with existing statuses only',async()=>{
 mock.mockImplementation(async(input)=>{
  const url=String(input);if(url.endsWith('/refresh'))return Response.json(session);
  if(url.includes('/api/doctor/me/appointments')){
   const date=new URL(url).searchParams.get('date');
   return Response.json({from:date,to:date,items:[{...item,date},{...item,date,appointmentId:'two',status:'SCHEDULED'},{...item,date,appointmentId:'three',status:'CANCELLED'}]});
  }
  return new Response('',{status:404});
 });
 render(<App/>);await screen.findByRole('region',{name:'Indicadores del día seleccionado'});
 const metrics=[...document.querySelectorAll('.doctor-kpi')];
 expect(metrics.map(x=>x.querySelector('strong')?.textContent)).toEqual(['3','1','1']);
 expect(metrics.map(x=>x.textContent)).toEqual(['Citas del día3','Confirmadas1','Programadas1']);
 expect(document.querySelectorAll('.doctor-appointment-list .doctor-appointment')).toHaveLength(3);
 expect(screen.queryByText('Horario disponible')).toBeNull();
});
it('KPI cards are zero for an empty day and do not fetch invented availability',async()=>{
 empty=true;render(<App/>);await screen.findByText('No tienes citas para esta fecha.');
 expect([...document.querySelectorAll('.doctor-kpi strong')].map(x=>x.textContent)).toEqual(['0','0','0']);
 expect(mock.mock.calls.some(([url])=>String(url).includes('availability'))).toBe(false);
 expect(screen.getByRole('heading',{name:'Agenda del día'})).toBeTruthy();
});
it('timeline retains an accessible time and detail action for each appointment',async()=>{
 await ready();
 expect(screen.getByLabelText('Línea de tiempo de citas')).toBeTruthy();
 const card=screen.getByRole('article');
 expect(within(card).getByText('08:00–08:30')).toBeTruthy();
 expect(card.querySelector('.doctor-patient-icon svg')?.getAttribute('aria-hidden')).toBe('true');
 await userEvent.click(within(card).getByRole('button',{name:'Ver cita'}));
 expect(screen.getByRole('region',{name:'Detalle de cita'}).textContent).toContain('Limpieza dental');
});
