<script lang="ts">
    import Fa from 'svelte-fa';
	import { faEye, faPlus } from '@fortawesome/free-solid-svg-icons';
	import { type SpeciesDatasetsInfo } from './data';

	export let row: SpeciesDatasetsInfo;
	export let dispatchFn;

	const eventDispatchFn = (type: string) => {
		return dispatchFn({ type, row });
	};

    	const buttons = [
		{
			icon: faPlus,
			color: 'variant-filled-primary',
			type: 'BEGIN'
		},
		{
			icon: faEye,
			color: 'variant-filled-secondary',
			type: 'CONTINUE'
		},
	];
</script>

<div class="flex gap-2 w-min">
	{#if row.hasMatchingProgress}
		<button
			title="VIEW PROGRESS"
			class={`btn btn-sm btn-icon rounded-md variant-filled-secondary`}
			on:click|preventDefault={() => eventDispatchFn('CONTINUE')}
		>
			<Fa icon={faEye} />
		</button>
	{:else}
		{#if row.hasHeaderMappings}
			<button
				title="GO TO TAILORING"
				class={`btn btn-sm btn-icon rounded-md variant-filled-primary`}
				on:click|preventDefault={() => eventDispatchFn('CONTINUE')}
			>
				<Fa icon={faPlus} />
			</button>
		{:else}
			<button
				title="START NEW MATCHING"
				class={`btn btn-sm btn-icon rounded-md variant-filled-primary`}
				on:click|preventDefault={() => eventDispatchFn('BEGIN')}
			>
				<Fa icon={faPlus} />
			</button>
		{/if}
	{/if}
</div>