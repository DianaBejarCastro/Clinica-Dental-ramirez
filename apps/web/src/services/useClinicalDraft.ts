import { useLayoutEffect, useRef } from 'react';
import { registerClinicalDraft } from './clinicalWriteScope';

/** Saves the mounted editor before changing its clinical context. */
export function useClinicalDraft(key: string, dirty: boolean, save: () => Promise<void>, enabled = true) {
  const state = useRef({ dirty, save });
  useLayoutEffect(() => { state.current = { dirty, save }; });
  useLayoutEffect(() => {
    if (!enabled) return;
    return registerClinicalDraft({ key, isDirty: () => state.current.dirty, save: () => state.current.save() });
  }, [key, enabled]);
}
