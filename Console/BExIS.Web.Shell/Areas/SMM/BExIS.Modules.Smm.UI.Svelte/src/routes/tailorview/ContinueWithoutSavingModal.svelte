<script lang="ts">
	import { getModalStore } from "@skeletonlabs/skeleton";
	import { goto } from "$app/navigation";
    import { type SpeciesMatchingRow } from "$lib/types/types";

	export let changedRows: SpeciesMatchingRow[];
	const modalStore = getModalStore();

    function handleContinue() {
        goto('/progressoverview');
        modalStore.close();
    }
</script>

<div class="p-5 rounded-lg bg-white grid gap-2">
	<label for="originalName">Changes detected</label>
	<div id="changesText">You are about to continue without saving. <b>{changedRows.length}</b> changed rows will be lost. Are you sure you want to continue?</div>
	<div class="flex gap-2 justify-end">
		<button class="btn variant-filled-error" on:click={() => modalStore.close()}>Cancel</button>
		<button class="btn variant-filled-success" on:click={handleContinue}>Continue</button>
	</div>
</div>