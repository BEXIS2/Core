<script lang="ts">
	import { getModalStore } from "@skeletonlabs/skeleton";

	const modalStore = getModalStore();

    async function handleSubmit() {
		if ($modalStore[0].response) {
			$modalStore[0].response(true);
		}

		modalStore.close();
    }
</script>

<div class="p-5 rounded-lg bg-white grid gap-2">

	<label for="originalName">Changes detected</label>
	<div id="changesText">Are you happy with your current selection? It can not be changed after the next stage!</div>
	<div class="flex gap-2 justify-end">
		<button class="btn variant-filled-error" on:click={() => modalStore.close()}>Cancel</button>
		<button class="btn variant-filled-success" on:click={handleSubmit}>Submit</button>
	</div>
</div>