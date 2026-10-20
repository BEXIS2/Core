<script lang="ts">
    import Fa from 'svelte-fa';
	import { faEye, faCheck, faCopy, faDownload, faTrash } from '@fortawesome/free-solid-svg-icons';
    import type { StepEntryRow } from './types';

	export let row: StepEntryRow;
	export let dispatchFn;

	let copied = false;
	let jobKey: string = row.stepQuickActions.jobKey;
	let done: boolean = row.stepStatus.done;
	let downloadLink: string = row.stepQuickActions.downloadLink;
	let matched: boolean = row.stepStatus.resultFileName != "";
  let matchPending: boolean = !matched && row.stepStatus.jobKey != "";
  let matchFailed: boolean = row.stepStatus.jobStatus == "Failed";
  let finishedReview: boolean = row.stepStatus.finishedReview;

    async function copyJobKey() {
        try {
            await navigator.clipboard.writeText(jobKey);
            copied = true;
            setTimeout(() => (copied = false), 2000);
        } catch (err) {
            console.error('Failed to copy job key:', err);
        }
    }

	const eventDispatchFn = (type: string) => {
		return dispatchFn({ type, row });
	};
</script>

<div class="flex gap-2 w-min">
	<button
		title={matched ? 'View result' : 'The file has not been matched yet or matching failed.'}
		disabled={(!matched && !matchPending) || matchFailed}
		class={`btn btn-sm btn-icon rounded-md variant-filled-secondary`}
		on:click|preventDefault={() => eventDispatchFn('READ')}
	>
		<Fa icon={faEye} />
	</button>

  {#if matched && !finishedReview}
    <button
      title="Mark this step as reviewed to continue!"
      class={`btn btn-sm btn-icon rounded-md variant-filled-primary`}
      on:click|preventDefault={() => eventDispatchFn('FINISH')}
    >
		<Fa icon={faCheck} />
	</button>
  {/if}

	{#if !matched && !done}
		<button
			title={'Delete step. Matching has failed against this api. You can safely delete this step or retry.'}
			class={`btn btn-sm btn-icon rounded-md variant-filled-error`}
			on:click|preventDefault={() => eventDispatchFn('DELETE')}
		>
			<Fa icon={faTrash} />
		</button>
	{/if}

	<button
      on:click={copyJobKey}
	  disabled={jobKey == ""}
      title={copied ? 'Copied Job Key!' : `Copy Job Key (${jobKey})`}
      class="btn btn-sm btn-icon rounded-md bg-slate-800 hover:bg-slate-700 active:bg-slate-600 text-slate-300 hover:text-white transition-colors border border-slate-700/60 focus:outline-none focus:ring-1 focus:ring-slate-500"
    >
      <Fa icon={copied ? faCheck : faCopy} size="0.85x" class={copied ? 'text-emerald-400' : ''} />
  </button>

	{#if downloadLink != "" && !matchFailed}
      <a
        href={downloadLink}
        download
        title="Download result file"
        class="btn btn-sm btn-icon rounded-md bg-emerald-500/15 hover:bg-emerald-500/25 text-emerald-400 border border-emerald-500/30 transition-colors focus:outline-none focus:ring-1 focus:ring-emerald-400"
      >
        <Fa icon={faDownload} size="0.85x" />
      </a>
    {:else}
      <button
        disabled
        title="No result file available for download"
        class="btn btn-sm btn-icon rounded-md bg-slate-800/40 text-slate-600 border border-slate-800/80 cursor-not-allowed opacity-40"
      >
        <Fa icon={faDownload} size="0.85x" />
      </button>
    {/if}
</div>