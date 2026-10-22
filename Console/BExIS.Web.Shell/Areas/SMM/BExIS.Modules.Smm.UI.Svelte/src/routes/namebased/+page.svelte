<script lang="ts">
    import { Page, pageContentLayoutType, Spinner } from "@bexis2/bexis2-core-ui";
	import { loadUnmatched, matchName, matchNameInternal } from "./services";
    import { matchingSelection } from '../../lib/stores/selectionStore';
    import type { ClbNameMatchingResult, NameMatchingResult, SpeciesMatchingRow } from "$lib/types/types";
	import NameApiMatchingSelector from "./NameApiMatchingSelector.svelte";
	import type { nameApiOption } from "./types";
	import NameClbResultView from "./NameClbResultView.svelte";
	import NameInteralResultView from "./NameInteralResultView.svelte";

    let selectedRow: SpeciesMatchingRow;
    let editedName: string;
    let results: NameMatchingResult;
    let selectedApiOption: nameApiOption;

    async function load() {
        let response = await loadUnmatched($matchingSelection.datasetId, $matchingSelection.versionId);
        if (!response.success) {
            throw response.error;
        }
        
        console.log(response.data.message);

        selectedRow = response.data.message[0];
        editedName = selectedRow.originalName;
        console.log(selectedRow);
    }

    async function requestNameMatch() {
        let apiIdentifier = "name_clb";
        let apiOptions = null;
        selectedRow.editedName = editedName;

        if (selectedApiOption.value == 'internal') {
            // Internal Matching
            const response = await matchNameInternal(selectedRow);
            if (!response.success) {
                console.error(response.error);
            } else {
                console.log(response.data);
            }
        } else {
            // External Api based Matching
            const response = await matchName(apiIdentifier, selectedRow, apiOptions);
            if (!response.success) {
                console.error(response.error);
            } else {
                console.log(response.data);
                results = response.data.data.data;
                console.log("RESULTS:");
                console.log(results);
            }
        }

    }

    function parseAsNameClbResult(r: NameMatchingResult): ClbNameMatchingResult {
        return r as ClbNameMatchingResult;
    }

    function parseAsInternalResult(r: NameMatchingResult): SpeciesMatchingRow[] {
        return r as SpeciesMatchingRow[];
    }

</script>

<Page 
	title="Name based matching" 
	note=""
	contentLayoutType={pageContentLayoutType.center}
>
    <div class="flex items-center gap-x-1">
		<button class="btn variant-filled-primary cursor-default p-2 py-1 text-sm"><b>Dataset ID {$matchingSelection.datasetId}</b></button>
		<button class="btn variant-filled-success cursor-default p-2 py-1 text-sm"><b>Verion Nr {$matchingSelection.versionNr}</b></button>
		<button class="btn variant-filled-primary cursor-default p-2 py-1 text-sm"><b>Version ID {$matchingSelection.versionId}</b></button>
	</div>

    
    {#await load()}
    <Spinner textCss="text-surface-800" label="Loading content and preparing visualization"/>
    {:then data}
        <NameApiMatchingSelector bind:selectedApiOption={selectedApiOption}></NameApiMatchingSelector>
        <div class="grid grid-cols-1">
            <span>Scientifc name: {selectedRow.originalName}</span>
            <span>Edited name: {selectedRow.originalName}</span>
        </div>
        <p>Edited name which will be used for matching:</p>
        <input type="text" id="editedName" class="input input-primary" bind:value={editedName} />
        <div class="flex items-center">

            <button class="btn variant-filled-success" on:click={requestNameMatch}>Match</button>
        </div>
        {#if selectedApiOption}
            <div class="text-3xl">
                Results
            </div>
            {#if selectedApiOption.value == 'name_clb'}
                <NameClbResultView
                    results={parseAsNameClbResult(results)}
                />
            {:else if selectedApiOption.value == 'internal'}
                <NameInteralResultView
                    results={parseAsInternalResult(results)}
                />
            {/if}
        {/if}



    {/await}
</Page>