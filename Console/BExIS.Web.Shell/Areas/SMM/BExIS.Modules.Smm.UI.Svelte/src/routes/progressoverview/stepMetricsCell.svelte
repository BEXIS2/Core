<script lang="ts">
import Fa from 'svelte-fa';
  import {
    faDatabase,
    faClock
  } from '@fortawesome/free-solid-svg-icons';
	import { formatDateTime } from '$lib/helper/formatDateTime';

    export let value;
    export let row: any;
    export let dispatchFn;
    export let column;

</script>

<!-- CELL 2: Input Metrics & Timing -->
  <div class="cell gap-2 px-3 border-r border-slate-800/80">
    <div class="flex items-center gap-1.5 text-slate-300 min-w-0">
      <Fa icon={faDatabase} class="text-slate-500 text-[10px] shrink-0" />
      <span class="font-mono font-medium truncate">
        {row.original.stepMetrics.numRows.toLocaleString()} 
        <span class="text-[10px] text-slate-500 font-normal">rows</span>
      </span>
    </div>

    <div class="flex items-center gap-1 text-[11px] font-mono text-slate-400 shrink-0">
      <Fa icon={faClock} class="text-slate-600 text-[10px]" />
      <span>{formatDateTime(row.original.stepMetrics.timeStamp)}</span>
    </div>
  </div>