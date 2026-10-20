<script lang="ts">
import Fa from 'svelte-fa';
  import { 
    faFileCircleCheck, 
    faFile,
    faCheckDouble,
    faHourglassStart,
  } from '@fortawesome/free-solid-svg-icons';

    export let value;
    export let row: any;
    export let dispatchFn;
    export let column;

    let matched: boolean = row.original.stepStatus.resultFileName != "";
    let matchPending: boolean = row.original.stepStatus.resultFileName == "" && row.original.stepStatus.jobKey != "";
    let done: boolean = row.original.stepStatus.done;
    let finishedReview: boolean = row.original.stepStatus.finishedReview;
    let api: string = row.original.stepStatus.apiIdentifier;
    let matchSource: string = row.original.stepStatus.matchSource != "" ? row.original.stepStatus.matchSource : "NA";
    let matchFailed: boolean = row.original.stepStatus.jobStatus == "Failed";
</script>



<!-- CELL 1: Process Identity & Status (3 Vertically Stacked Rows) -->
  <div class="cell flex flex-col justify-center gap-1.5 min-w-0 pr-3 border-r border-slate-800/80">
    
    <!-- Row 1: Status (Matched & Done) -->
    <div class="flex items-center gap-2">
      <span class="w-12 text-[10px] font-semibold uppercase tracking-wider text-slate-400 shrink-0">
        Status:
      </span>
      <div class="flex items-center gap-2 min-w-0 text-[11px]">
        <!-- Matched Indicator -->
        {#if matched}
          <span class="inline-flex items-center gap-1 text-emerald-400 font-medium" title="Result file generated">
            <Fa icon={faFileCircleCheck} size="0.9x" />
            <span>Matched</span>
          </span>
        {:else}
          {#if matchFailed}
            <span class="inline-flex items-center gap-1 text-error-500 font-medium" title="No result file generated">
              <Fa icon={faFile} size="0.9x" />
              <span>Match failed</span>
            </span>
          {:else if matchPending}
            <span class="inline-flex items-center gap-1 text-slate-500 font-medium" title="No result file generated">
              <Fa icon={faFile} size="0.9x" />
              <span>Match pending</span>
            </span>
          {:else}
            <span class="inline-flex items-center gap-1 text-slate-500 font-medium" title="No result file generated">
              <Fa icon={faFile} size="0.9x" />
              <span>No match</span>
            </span>
          {/if}
        {/if}

        <span class="text-slate-700">|</span>

        <!-- Done Indicator -->
        {#if finishedReview}
          <span class="inline-flex items-center gap-1 text-indigo-400 font-medium" title="User evaluation complete">
            <Fa icon={faCheckDouble} size="0.9x" />
            <span>Evaluated</span>
          </span>
        {:else}
          <span class="inline-flex items-center gap-1 text-amber-400/90 font-medium" title="Pending user review">
            <Fa icon={faHourglassStart} size="0.85x" />
            <span>Needs review</span>
          </span>
        {/if}
      </div>
    </div>

    <!-- Row 2: API -->
    <div class="flex items-center gap-2">
      <span class="w-12 text-[10px] font-semibold uppercase tracking-wider text-slate-400 shrink-0">
        API:
      </span>
      <span class="font-semibold text-slate-100 truncate text-[12px]" title={api}>
        {api}
      </span>
    </div>

    <!-- Row 3: Source -->
    <div class="flex items-center gap-2">
      <span class="w-12 text-[10px] font-semibold uppercase tracking-wider text-slate-400 shrink-0">
        Source:
      </span>
      <span class="px-1.5 py-0.5 rounded text-[10px] font-medium bg-slate-800/90 text-slate-300 border border-slate-700/60 truncate">
        {matchSource}
      </span>
    </div>

  </div>