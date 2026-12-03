import { writable } from 'svelte/store';
import type { StepEntryRow } from './types';
let matchingJobRows: StepEntryRow[] = [

]

export let matchingJobStore = writable<StepEntryRow[]>(matchingJobRows);