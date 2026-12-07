<script lang="ts">
    import { notificationStore, notificationType, Page, pageContentLayoutType, Spinner } from "@bexis2/bexis2-core-ui";
	import { loadUnmatched, matchName, matchNameInternal } from "./services";
    import { matchingSelection } from '../../lib/stores/selectionStore';
    import type { SpeciesMatchingRow } from "$lib/types/types";
    import type { NameMatchingResult, ClbNameMatchingResult } from "./types";
	import NameApiMatchingSelector from "./NameApiMatchingSelector.svelte";
	import type { nameApiOption } from "./types";
	import NameClbResultView from "./NameClbResultView.svelte";
	import NameInteralResultView from "./NameInteralResultView.svelte";
	import DataCleaningConfig from "$lib/components/DataCleaningConfig.svelte";
    import { _cleanConfig, cleanName } from "$lib/helper/dataCleaning";

    let unmatchedRows: SpeciesMatchingRow[];
    let lastIndex: number = -1;
    let currentIndex: number = 0;
    let selectedRow: SpeciesMatchingRow;
    let editedName: string;
    let results: NameMatchingResult | undefined;
    let selectedApiOption: nameApiOption;

    let cleanConfig = _cleanConfig;
    let processingDataCleaning: boolean = false;

    // if user already accepted the currently shown matching result
    let currentResultAccepted: boolean = false;

    async function load() {
        let response = await loadUnmatched($matchingSelection.datasetId, $matchingSelection.versionId);
        if (!response.success) {
            throw response.error;
        }

        unmatchedRows = response.data.message;

        if (unmatchedRows == null || unmatchedRows == undefined) {
            notificationStore.showNotification({
                notificationType: notificationType.warning,
                message: `Could not find any unmatched rows in your matching data.`
            });
            return;
        }

        if (unmatchedRows.length == 0) {
            notificationStore.showNotification({
                notificationType: notificationType.warning,
                message: `Could not find any unmatched rows in your matching data.`
            });
            return;
        }

        selectedRow = unmatchedRows[currentIndex];
    }

    // Ensure index stays in bounds if array changes
    $: if (unmatchedRows?.length > 0 && currentIndex >= unmatchedRows.length) {
        currentIndex = unmatchedRows.length - 1;
    }

    // Ensure Index bounds
    $: if (currentIndex < 0) {
        currentIndex = 0;
    }

    // Change selected row on index or data change
    $: selectedRow = unmatchedRows?.[currentIndex];

    // Runs when selectedRow changes
    $: if (selectedRow && currentIndex != lastIndex) {
        lastIndex = currentIndex;
        toggleDataCleaning();
        selectedRow.status = '—';
        selectedRow.authorship = selectedRow.originalAuthor || '—';
        selectedRow.code = '—';
        selectedRow.rank = selectedRow.originalRank || '—';
    }

    // reset results when selectedApiOptions change
    $: if (selectedApiOption) {
        results = undefined;
    }

    function nextRow() {
        if (currentIndex < unmatchedRows.length - 1) {
            results = undefined;
            currentIndex++;
        }
    }

    function prevRow() {
        if (currentIndex > 0) {
            results = undefined;
            currentIndex--;
        }
    }

    async function toggleDataCleaning() {
        if (!selectedRow) {
            return;
        }

        selectedRow.cleanedName = cleanName(selectedRow.originalName);
        selectedRow.editedName = selectedRow.cleanedName;
        editedName = selectedRow.cleanedName;
    }

    function onInputEditedName(e: Event) {
        if (selectedRow) {
            selectedRow.editedName = editedName;
        }

        console.log(`EditedName: ${editedName}`);
        console.log(`selectedRow.editedName: ${selectedRow.editedName}`);
    }

    async function requestNameMatch() {
        let apiIdentifier = "name_clb";
        let apiOptions = null;
        selectedRow.editedName = editedName;

        results = undefined;

        if (selectedApiOption.value == 'internal') {
            // Internal Matching
            const response = await matchNameInternal(selectedRow);
            if (!response.success) {
                console.error(response.error);
            } else {
                console.log("RESPONSE DATA:");
                console.log(response.data);
                results = response.data.data;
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

    function parseAsNameClbResult(r: NameMatchingResult | undefined): ClbNameMatchingResult {
        return r as ClbNameMatchingResult;
    }

    function parseAsInternalResult(r: NameMatchingResult | undefined): SpeciesMatchingRow[] {
        return r as SpeciesMatchingRow[];
    }

    // Example
    // function parseAsCustomNameApiResult(r: NameMatchingResult | undefined): CustomApiNameMatchingResult {
    //     return r as CustomApiNameMatchingResult;
    // }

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

    <h2 class="h2">Name based matching</h2>

    <p>Select an API or match directly against BEXIS data. Apply data cleaning options. Edit your name in the text input field. The <b>Edited Name</b> is the input for the matching API.</p>

    {#await load()}
    <Spinner textCss="text-surface-800" label="Loading content and preparing visualization"/>
    {:then data}
        <DataCleaningConfig 
            bind:cleanConfig={cleanConfig}
            bind:processingDataCleaning={processingDataCleaning}
            toggleDataCleaning={toggleDataCleaning}
        />

        <div class="text-3xl">Input</div>
        <div class="w-full mx-auto font-sans">
            {#if unmatchedRows.length === 0}
                <!-- Empty State -->
                <div class="bg-white rounded-2xl shadow-sm p-12 text-center text-gray-500 border border-gray-100">
                <svg class="w-12 h-12 mx-auto text-gray-300 mb-3" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"></path>
                </svg>
                <p class="text-base font-medium text-gray-700">No unmatched species rows available.</p>
                </div>
            {:else}
                <!-- Main Side-by-Side Grid Layout -->
                <div class="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
                    <div class="lg:col-span-7 bg-white rounded-2xl shadow-xl border border-gray-100 overflow-hidden transition-all duration-300">
        
                        <!-- Card Header with Navigation Controls -->
                        <div class="bg-gradient-to-r from-emerald-600 to-teal-700 px-6 py-4 text-white flex items-center justify-between">
                            <div class="flex items-center space-x-3">
                            <span class="bg-emerald-800/60 text-emerald-100 text-xs font-semibold px-2.5 py-1 rounded-full uppercase tracking-wider">
                                Matching data
                            </span>
                            <span class="text-sm font-medium text-emerald-100">
                                Record {currentIndex + 1} of {unmatchedRows.length}
                            </span>
                            </div>

                            <!-- Left / Right Arrow Navigation -->
                            <div class="flex items-center space-x-2">
                            <button 
                                on:click={prevRow} 
                                disabled={currentIndex === 0}
                                class="p-2 rounded-full bg-white/10 hover:bg-white/20 disabled:opacity-30 disabled:cursor-not-allowed transition text-white focus:outline-none focus:ring-2 focus:ring-white/50"
                                aria-label="Previous species"
                            >
                                <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 19l-7-7 7-7"></path>
                                </svg>
                            </button>
                            
                            <button 
                                on:click={nextRow} 
                                disabled={currentIndex === unmatchedRows.length - 1}
                                class="p-2 rounded-full bg-white/10 hover:bg-white/20 disabled:opacity-30 disabled:cursor-not-allowed transition text-white focus:outline-none focus:ring-2 focus:ring-white/50"
                                aria-label="Next species"
                            >
                                <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7"></path>
                                </svg>
                            </button>
                            </div>
                        </div>

                        <!-- Card Body Content -->
                        {#if selectedRow}
                            <div class="p-6 space-y-6">
                            
                            <!-- Name Progression Grid -->
                            <div class="grid grid-cols-1 md:grid-cols-3 gap-4 bg-gray-50 p-4 rounded-xl border border-gray-100/80">
                                <div>
                                <span class="block text-xs font-semibold text-gray-400 uppercase tracking-wider mb-1">Original Name</span>
                                <span class="text-sm font-medium text-gray-700 italic">{selectedRow.originalName || '—'}</span>
                                </div>
                                <div>
                                <span class="block text-xs font-semibold text-gray-400 uppercase tracking-wider mb-1">Cleaned Name</span>
                                <span class="text-sm font-medium text-gray-700 italic">{selectedRow.cleanedName || '—'}</span>
                                </div>
                                <div>
                                <span class="block text-xs font-semibold text-emerald-600 uppercase tracking-wider mb-1">Edited Name</span>
                                <span class="text-sm font-bold text-emerald-700 italic">{selectedRow.editedName || '—'}</span>
                                </div>
                            </div>

                            <!-- Optional Metadata (Code, Rank, Status, Authorship) -->
                            {#if selectedRow.code || selectedRow.originalRank || selectedRow.status || selectedRow.originalAuthorship}
                                <div class="grid grid-cols-2 sm:grid-cols-4 gap-3 bg-emerald-50/50 p-3.5 rounded-xl border border-emerald-100/60 text-xs">
                                {#if selectedRow.code}
                                    <div>
                                    <span class="block text-emerald-800/60 font-semibold uppercase tracking-wider text-[10px]">Code</span>
                                    <span class="font-medium text-emerald-900">{selectedRow.code}</span>
                                    </div>
                                {/if}
                                {#if selectedRow.rank}
                                    <div>
                                    <span class="block text-emerald-800/60 font-semibold uppercase tracking-wider text-[10px]">Rank</span>
                                    <span class="font-medium text-emerald-900">{selectedRow.rank}</span>
                                    </div>
                                {/if}
                                {#if selectedRow.status}
                                    <div>
                                    <span class="block text-emerald-800/60 font-semibold uppercase tracking-wider text-[10px]">Status</span>
                                    <span class="font-medium text-emerald-900">{selectedRow.status}</span>
                                    </div>
                                {/if}
                                {#if selectedRow.originalAuthorship}
                                    <div class="col-span-2 sm:col-span-1">
                                    <span class="block text-emerald-800/60 font-semibold uppercase tracking-wider text-[10px]">Authorship</span>
                                    <span class="font-medium text-emerald-900 truncate block">{selectedRow.originalAuthorship || '—'}</span>
                                    </div>
                                {/if}
                                </div>
                            {/if}

                            <!-- Status Indicator -->
                            <div class="flex items-center justify-between pt-1 pb-1 border-t border-gray-100">
                                <span class="text-sm font-medium text-gray-600">Confirmation Status:</span>
                                <span class={`px-3 py-1 rounded-full text-xs font-semibold flex items-center space-x-1.5 ${
                                selectedRow.confirmedByUser 
                                    ? 'bg-emerald-100 text-emerald-800' 
                                    : 'bg-amber-100 text-amber-800'
                                }`}>
                                <span class={`w-2 h-2 rounded-full ${selectedRow.confirmedByUser ? 'bg-emerald-500' : 'bg-amber-500'}`}></span>
                                <span>{selectedRow.confirmedByUser ? 'Confirmed' : 'Pending Confirmation'}</span>
                                </span>
                            </div>

                            <!-- Taxonomic Classification Grid -->
                            <div class="bg-slate-50 rounded-xl p-4 border border-slate-100 space-y-3">
                                <h4 class="text-xs font-bold text-slate-500 uppercase tracking-wider">Taxonomic Hierarchy</h4>
                                
                                <div class="grid grid-cols-2 sm:grid-cols-3 gap-2.5 text-xs">
                                <div class="bg-white p-2.5 rounded-lg border border-slate-200/60 shadow-xs">
                                    <span class="block text-slate-400 font-medium">Kingdom</span>
                                    <span class="font-semibold text-slate-700 truncate block">{selectedRow.originalKingdom || '—'}</span>
                                </div>
                                <div class="bg-white p-2.5 rounded-lg border border-slate-200/60 shadow-xs">
                                    <span class="block text-slate-400 font-medium">Phylum</span>
                                    <span class="font-semibold text-slate-700 truncate block">{selectedRow.originalPhylum || '—'}</span>
                                </div>
                                <div class="bg-white p-2.5 rounded-lg border border-slate-200/60 shadow-xs">
                                    <span class="block text-slate-400 font-medium">Class</span>
                                    <span class="font-semibold text-slate-700 truncate block">{selectedRow.originalClass || '—'}</span>
                                </div>
                                <div class="bg-white p-2.5 rounded-lg border border-slate-200/60 shadow-xs">
                                    <span class="block text-slate-400 font-medium">Order</span>
                                    <span class="font-semibold text-slate-700 truncate block">{selectedRow.originalOrder || '—'}</span>
                                </div>
                                <div class="bg-white p-2.5 rounded-lg border border-slate-200/60 shadow-xs">
                                    <span class="block text-slate-400 font-medium">Family</span>
                                    <span class="font-semibold text-slate-700 truncate block">{selectedRow.originalFamily || '—'}</span>
                                </div>
                                <div class="bg-white p-2.5 rounded-lg border border-slate-200/60 shadow-xs">
                                    <span class="block text-slate-400 font-medium">Genus</span>
                                    <span class="font-semibold text-slate-700 truncate block">{selectedRow.originalGenus || '—'}</span>
                                </div>
                                </div>
                            </div>

                            </div>
                        {/if}
                    </div>

                    <div class="col-span-5">
                        <NameApiMatchingSelector bind:selectedApiOption={selectedApiOption}></NameApiMatchingSelector>
            
                        <p>Edited name which will be used for matching:</p>
                        
                        <input type="text" id="editedName" class="input input-primary" bind:value={editedName} on:input={onInputEditedName} />
                        
                        <button class="btn variant-filled-success mt-2" on:click={requestNameMatch}>Match</button>

                        {#if results != undefined && selectedRow.confirmedByUser == false}
                            <p class="text-xs sm:text-sm font-medium text-red-600 dark:text-red-400">
                                You have unconfirmed matching results! Changing record or api will loose your current results.
                            </p>
                        {/if}
                    </div>
                </div>
            {/if}
        </div>

        {#if selectedApiOption}
            <div class="text-3xl">
                Results
            </div>
            {#if selectedApiOption.value == 'name_clb'}
                <NameClbResultView
                    results={parseAsNameClbResult(results)}
                    bind:selectedRow={selectedRow}
                />
            {:else if selectedApiOption.value == 'internal'}
                <NameInteralResultView
                    results={parseAsInternalResult(results)}
                    bind:selectedRow={selectedRow}
                />
            {/if}
        {/if}



    {/await}
</Page>