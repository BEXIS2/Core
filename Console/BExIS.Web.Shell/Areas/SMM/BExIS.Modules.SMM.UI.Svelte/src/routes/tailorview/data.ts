import { writable } from 'svelte/store';
import { type SpeciesMatchingRow } from "$lib/types/types";


let rows: SpeciesMatchingRow[] = []

// shows all matching data
export let tailorEditStore = writable<SpeciesMatchingRow[]>(rows);

// shows only currently edited matching data
export let tailorOnlyEditsStore = writable<SpeciesMatchingRow[]>(rows);
