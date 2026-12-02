import { useState } from 'react';
import type { Finding } from './api';

export const comparableFindings = (findings: Finding[]) => JSON.stringify(findings.map(f => ({
  dentalToothId:f.dentalToothId, findingTypeId:f.findingTypeId, surfaceIds:[...f.surfaceIds].sort((a,b)=>a-b),
  observation:f.observation||null, treatmentStage:f.treatmentStage||null, material:f.material||null, clinicalStatus:f.clinicalStatus||null,
})).sort((a,b)=>JSON.stringify(a).localeCompare(JSON.stringify(b))));

/** Undo affects the local working copy only; persisted clinical events are immutable. */
export function useOdontogramDraft() {
  const [snapshots,setSnapshots]=useState<Finding[][]>([[]]), [index,setIndex]=useState(0);
  return {
    findings:snapshots[index], canUndo:index>0, canRedo:index<snapshots.length-1,
    reset:(values:Finding[])=>{setSnapshots([values.map(f=>({...f,surfaceIds:[...f.surfaceIds]}))]);setIndex(0);},
    change:(values:Finding[])=>{setSnapshots(current=>[...current.slice(0,index+1),values]);setIndex(index+1);},
    undo:()=>setIndex(value=>Math.max(0,value-1)), redo:()=>setIndex(value=>Math.min(snapshots.length-1,value+1)),
  };
}
