import { createRoot } from 'react-dom/client';
import { AuthProvider } from './modules/auth/AuthProvider';
import OdontogramPanel from './modules/doctor/odontogram/OdontogramPanel';
import { setSession } from './services/api';
import type { Catalogs, Detail, Exam } from './modules/doctor/odontogram/api';
import type { Review } from './modules/doctor/clinical/types';
import './admin.css';

const session={accessToken:'preview-token',expiresAt:'2099-01-01',user:{id:'doctor-preview',firstName:'Lucía',lastName:'Ramírez',email:'lucia@example.test',roles:['DOCTOR'],permissions:['clinical_history.view','clinical_history.create','clinical_history.update','users.view']}};
setSession(session);
const teeth:Catalogs['teeth']=[];
for(const quadrant of [1,2,4,3]){
  const positions=Array.from({length:8},(_,index)=>index+1);
  if([1,4].includes(quadrant))positions.reverse();
  for(const number of positions){
    const fdiCode=quadrant*10+number;
    teeth.push({id:fdiCode,fdiCode,quadrant,dentitionClass:'PERMANENT',toothType:number<3?'INCISOR':number===3?'CANINE':number<6?'PREMOLAR':'MOLAR',displayOrder:teeth.length,isActive:true});
  }
}
for(const quadrant of [5,6,8,7]){
  const positions=Array.from({length:5},(_,index)=>index+1);
  if([5,8].includes(quadrant))positions.reverse();
  for(const number of positions){
    const fdiCode=quadrant*10+number;
    teeth.push({id:fdiCode,fdiCode,quadrant,dentitionClass:'PRIMARY',toothType:number<3?'INCISOR':number===3?'CANINE':'MOLAR',displayOrder:teeth.length,isActive:true});
  }
}
const catalogs:Catalogs={teeth,surfaces:[{id:1,code:'VESTIBULAR',name:'Vestibular',displayOrder:0,isActive:true},{id:2,code:'OCCLUSAL_INCISAL',name:'Oclusal / incisal',displayOrder:1,isActive:true},{id:3,code:'LINGUAL_PALATAL',name:'Lingual / palatina',displayOrder:2,isActive:true},{id:4,code:'MESIAL',name:'Mesial',displayOrder:3,isActive:true},{id:5,code:'DISTAL',name:'Distal',displayOrder:4,isActive:true}],findings:[{id:1,code:'HEALTHY',name:'Sano',category:'CONDITION',appliesToSurface:false,appliesToWholeTooth:true,displayOrder:0,isActive:true},{id:2,code:'CARIES',name:'Caries',category:'CONDITION',appliesToSurface:true,appliesToWholeTooth:false,displayOrder:1,isActive:true},{id:3,code:'RESTORATION',name:'Obturación',category:'RESTORATION',appliesToSurface:true,appliesToWholeTooth:false,displayOrder:2,isActive:true},{id:4,code:'CROWN_ADAPTED',name:'Corona',category:'RESTORATION',appliesToSurface:false,appliesToWholeTooth:true,displayOrder:3,isActive:true},{id:5,code:'IMPLANT',name:'Implante',category:'TREATMENT',appliesToSurface:false,appliesToWholeTooth:true,displayOrder:4,isActive:true},{id:6,code:'MISSING_TOOTH',name:'Ausente',category:'CONDITION',appliesToSurface:false,appliesToWholeTooth:true,displayOrder:5,isActive:true},{id:7,code:'OTHER',name:'Otro',category:'OTHER',appliesToSurface:true,appliesToWholeTooth:true,displayOrder:6,isActive:true}]};
const exam:Exam={id:'preview-odontogram',patientProfileId:'preview-patient',clinicalEncounterId:'preview-encounter',clinicalDate:'2026-11-19T12:00:00Z',dentitionMode:'PERMANENT',status:'DRAFT',createdByDoctorName:'Dra. Lucía Ramírez',previousExamId:null,isLatest:true,revision:0,generalNotes:'Observaciones clínicas registradas para la consulta de evaluación odontológica.',finalizedAt:null,finalizedByDoctorProfileId:null};
const detail:Detail={exam,findings:[{id:'f1',createdAt:'2026-11-19T12:00:00Z',dentalToothId:16,findingTypeId:2,surfaceIds:[2],observation:'Lesión oclusal'},{id:'f2',createdAt:'2026-11-19T12:00:00Z',dentalToothId:24,findingTypeId:4,surfaceIds:[],observation:null},{id:'f3',createdAt:'2026-11-19T12:00:00Z',dentalToothId:36,findingTypeId:6,surfaceIds:[],observation:null},{id:'f4',createdAt:'2026-11-19T12:00:00Z',dentalToothId:46,findingTypeId:3,surfaceIds:[4],observation:null}]};
const review:Review={id:'preview-review',stateReviewId:null,reviewedAt:'2026-11-19T12:00:00Z',noKnownAllergies:false,notes:'Paciente refiere control médico previo a cirugía.',allergies:[{name:'Penicilina',reaction:'Urticaria',severity:null,isCurrentlyActive:true}],conditions:[{conditionName:'Hipertensión arterial',details:null,isCurrentlyActive:true}],medications:[{medicationName:'Losartán 50 mg',dose:'50 mg',frequency:'Diaria',reason:null,isCurrentlyActive:true}]};
const json=(value:unknown,status=200)=>new Response(JSON.stringify(value),{status,headers:{'Content-Type':'application/json'}});
window.fetch=async(input:RequestInfo|URL)=>{
  const url=new URL(typeof input==='string'?input:input instanceof Request?input.url:String(input));
  if(url.pathname==='/api/auth/refresh')return json(session);
  if(url.pathname.endsWith('/dental-catalogs/teeth'))return json(teeth);
  if(url.pathname.endsWith('/dental-catalogs/surfaces'))return json(catalogs.surfaces);
  if(url.pathname.endsWith('/dental-catalogs/finding-types'))return json(catalogs.findings);
  if(url.pathname.endsWith('/patients/preview-patient/odontograms'))return json([exam]);
  if(url.pathname.endsWith('/odontograms/preview-odontogram'))return json(detail);
  return json({title:'No disponible en la vista aislada.'},404);
};

createRoot(document.getElementById('root')!).render(<AuthProvider><main className="odo-preview-content" style={{width:'100%',maxWidth:1240,margin:'0 auto'}}><OdontogramPanel patientId="preview-patient" encounterId="preview-encounter" patient={{id:'preview-patient',userId:'preview-user',firstName:'Carlos Andrés',lastName:'Morales Pérez',age:32,birthDate:'1994-01-15',gender:'M',documentType:'CI',documentNumber:'7365842',documentCountryCode:'BO',phone:'+591 70123456',email:'carlos.morales@example.test',bloodType:'O+',emergencyContactName:'María Pérez',emergencyContactPhone:'70000000'}} appointment={{id:'preview-appointment',date:'2026-11-19',startTime:'10:00:00',endTime:'10:30:00',reason:'Evaluación general y planificación de tratamiento odontológico.',center:'Sucursal Central',status:'CONFIRMED'}} admission={{id:'preview-admission',patientProfileId:'preview-patient',cityOrOrigin:'Oruro',officeAddress:null,officePhone:null,maritalStatus:'Casado/a',occupation:'Ingeniero',birthPlace:'Oruro',familyHistory:'Antecedentes familiares de hipertensión arterial.',pregnancyStatus:null,previousSurgery:false,currentMedicalTreatment:true,currentMedication:true,unusualAnesthesiaReaction:false,postInjuryBleeding:false,drugAllergy:true,frequentFainting:false,surgicalRisk:false,medicalAlerts:'Hipertensión - Control previo a cirugía',referredBy:'Dra. Lucía Ramírez',consultationReason:'Evaluación general y planificación de tratamiento odontológico.',status:'DRAFT',draft:true,updatedAt:'2026-11-19T12:00:00Z',completedAt:null,updatedByUserId:'doctor-preview'}} latestReview={review} episodes={[{id:'preview-episode',title:'Evaluación odontológica',status:'OPEN',startedAt:'2026-11-19T12:00:00Z',anamnesis:{chiefComplaint:'Evaluación general',painSince:'No refiere dolor',isPainConstant:null,coldSensitivity:null,heatSensitivity:null,painWhenChewing:null,wakesFromPain:null,painMedicationTaken:null,painIntensity:null,initialObservations:'Control preventivo'},anamnesisRecordedAt:'2026-11-19T12:00:00Z'}]} readOnly={false} canPrint onNext={()=>{}}/></main></AuthProvider>);
window.setTimeout(()=>{const panel=document.querySelector('.odo-clinical-screen'),actions=document.querySelector('.odo-toolbar-actions'),toolbar=document.querySelector('.odo-toolbar');const result={viewport:window.innerWidth,document:document.documentElement.scrollWidth,panel:panel?.getBoundingClientRect().width,panelScroll:panel?.scrollWidth,toolbar:toolbar?.getBoundingClientRect().width,actions:actions?.getBoundingClientRect().width,actionsDisplay:actions?getComputedStyle(actions).display:'none',containerMatch:!!panel?.matches(':hover')};document.body.dataset.layoutCheck=JSON.stringify(result);const output=document.createElement('output');output.textContent=JSON.stringify(result);output.style.cssText='position:fixed;z-index:9999;right:4px;bottom:4px;max-width:95vw;padding:4px;background:#fffcaa;color:#111;font:11px monospace;';document.body.append(output);},1500);
