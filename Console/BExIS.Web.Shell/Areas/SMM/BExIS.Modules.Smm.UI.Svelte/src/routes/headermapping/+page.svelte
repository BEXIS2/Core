<script lang="ts">
	import { ErrorMessage, Page, pageContentLayoutType, positionType, Spinner } from "@bexis2/bexis2-core-ui";
    import { loadDataStructure } from "./services";
    import type { HeaderMappings, MappingEntry } from "$lib/types/types";
    import type { DataStructureEditModel, MultiSelectSourceDetailed } from "./types";
	import { MultiSelect } from "@bexis2/bexis2-core-ui";
    import { submitHeaderMappings } from "./services";
    import { matchingSelection } from '../../lib/stores/selectionStore';
	import { goto } from "$app/navigation";
	import { Modal, getModalStore } from '@skeletonlabs/skeleton';
	import SubmitMappingsModal from "./SubmitMappingsModal.svelte";

    const modalStore = getModalStore();

    let dataStructure: DataStructureEditModel;
    let headerMappings: HeaderMappings = {
        datastructureId: -1,
        datasetId: 1,
        mappings: []
    };
    let selectedOptionsHelper: MultiSelectSourceDetailed[] = [];
    $: headerMappingOptions = [
		{ value: 'IGNORE', label: 'IGNORE' },
		{ value: 'scientificName', label: 'Scientific name' },
		{ value: 'authorship', label: 'Authorship' },
		{ value: 'rank', label: 'Rank' },
		{ value: 'kingdom', label: 'Kingdom' },
        { value: 'phylum', label: 'Phylum' },
        { value: 'class', label: 'Class' },
        { value: 'order', label: 'Order' },
        { value: 'family', label: 'Family' },
        { value: 'genus', label: 'Genus' },
		// ...
	]
    $: headerMappingValid = false;
    $: handlingSubmit = false;

    async function load() {
        const response = await loadDataStructure($matchingSelection.datastructureId);
        if (!response.success) {
            throw response.error;
        }

        var dataStructureHelper: DataStructureEditModel = response.data;
        
        // build headerMappings and pre-assign values if possible based on meanings
        for (let i = 0; i < dataStructureHelper.variables.length; i++) {
            // TODO: maybe refine this a little bit more
            const hasScientificName: boolean = dataStructureHelper.variables[i].meanings.some(
                (m) => m.text === "scientificName"
            );

            const hasKingdom: boolean = dataStructureHelper.variables[i].meanings.some(
                (m) => m.text === "kingdom"
            );

            const hasTaxonRank: boolean = dataStructureHelper.variables[i].meanings.some(
                (m) => m.text === "taxonRank"
            );

            var preassignedMapping: string = "IGNORE";

            if (hasScientificName) {
                preassignedMapping = "scientificName";
            } else if (hasKingdom) {
                preassignedMapping = "kingdom";
            } else if (hasTaxonRank) {
                preassignedMapping = "rank";
            }

            headerMappings.mappings.push({
                variableId: dataStructureHelper.variables[i].id,
                variableName: dataStructureHelper.variables[i].name,
                headerMapping: preassignedMapping
            })
            headerMappings.datastructureId = dataStructureHelper.id;

            tidyMappingsAfterChange(preassignedMapping);
        }

        dataStructure = dataStructureHelper;
        headerMappings.datasetId = $matchingSelection.datasetId;
        headerMappings.datastructureId = $matchingSelection.datastructureId;

        validateHeaderMappings();
    }

    // remove/add Mapping options based on the selected value
    function tidyMappingsAfterChange(value: string) {
        const itemToMove = headerMappingOptions.find(item => item.value === value);
        
        // remove from options (on select)
        if (value !== "IGNORE") {
            if (itemToMove) {
                selectedOptionsHelper = [...selectedOptionsHelper, itemToMove];
                headerMappingOptions = headerMappingOptions.filter(item => item.value !== value);
            }
        }
    
        // add to options (on deselect)
        for (let i = 0; i < selectedOptionsHelper.length; i++) {
            const target: MultiSelectSourceDetailed = selectedOptionsHelper[i];
            const targetHeaderMapping: MappingEntry | undefined = headerMappings.mappings.find(item => item.headerMapping === target.value);
            if (!targetHeaderMapping) {
                headerMappingOptions = [...headerMappingOptions, target];
                selectedOptionsHelper = selectedOptionsHelper.filter(item => item.value !== target.value);
            }
        }

        validateHeaderMappings();
    }

    // handles MultiSelect change event
    function handleHeaderMappingChanged(e: CustomEvent<any>) {
        const value: string = e.detail.value;
        
        tidyMappingsAfterChange(value);
	}

    // check if HeaderMappings is in a state that allows for submission
    function validateHeaderMappings() {
        // TODO: extend this when conditions are clearer
		if (headerMappings.mappings.filter(item => item.headerMapping == 'scientificName').length != 1) {
			headerMappingValid = false;
			return;
		} else {
            headerMappingValid = true;
        }
    }

    async function prepareForSubmit() {
        modalStore.trigger({
            type: 'component',
            title: `Submitting user changes`,
            component: {
                ref: SubmitMappingsModal,
                props: { }
            },
            response: async (checkTruth: boolean) => {
                if (checkTruth) {
                    await handleSubmit();
                } else {
                    modalStore.close();
                }
            }
        });
    }

    async function handleSubmit() {
        handlingSubmit = true;
        console.log(headerMappings);

        const response = await submitHeaderMappings(headerMappings, $matchingSelection.datasetId, $matchingSelection.versionId);
        if (!response.success) {
            console.error(response.error.message);
            handlingSubmit = false;
        } else {
            goto("/progressoverview");
        }
    }

</script>

<Page 
	title="Header Mapping" 
	note=""
	contentLayoutType={pageContentLayoutType.center}
>

<div class="flex items-center gap-x-1">
    <button class="btn variant-filled-primary cursor-default p-2 py-1 text-sm"><b>Dataset ID {$matchingSelection.datasetId}</b></button>
    <button class="btn variant-filled-success cursor-default p-2 py-1 text-sm"><b>Verion Nr {$matchingSelection.versionNr}</b></button>
    <button class="btn variant-filled-primary cursor-default p-2 py-1 text-sm"><b>Version ID {$matchingSelection.versionId}</b></button>
    <button class="btn variant-filled-success cursor-default p-2 py-1 text-sm"><b>Datastructure ID {$matchingSelection.datastructureId}</b></button>
    {#if dataStructure != null}
        <button class="btn variant-filled-primary cursor-default p-2 py-1 text-sm"><b>{dataStructure.variables.length} Columns</b></button>
    {/if}
</div>

<h2 class="h2">Select header mapping</h2>

<p>
    The <b>original column headers</b> are shown on the <b>left</b>. <b>Selectable mappings</b> are shown on the <b>right</b>. Some mappings might already be pre-assigned based on your datasets metadata. Please try to select as many matching mappings as possible, but at the very least select a scientificName mapping.
    For columns that have no clear associated mapping, just select IGNORE. If there are no conflicts, you should be able to submit the mappings with the button below.
</p>

<p>
    This information is used to cut off unnecessary data and help matching APIs understand your data better. Your original data will <b>NOT</b> be changed at any step and will remain fully functional.
</p>


{#await load()}
    <Spinner textCss="text-surface-800" label="Loading datastructure and column mappings"/>
{:then data}

    {#if !headerMappingValid}
        <p class="text-xs sm:text-sm font-medium text-red-600 dark:text-red-400">
            Please specify at least the column for scientific name.
        </p>
    {/if}

    <!-- Table Header -->
    <div class="grid grid-cols-12 bg-gray-50 dark:bg-gray-800/80 px-4 py-3 border-b border-gray-200 dark:border-gray-700 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider items-center">
        <div class="col-span-5">Dataset Column</div>
        <div class="col-span-2 text-center"></div>
        <div class="col-span-5">Map to Target Fields</div>
    </div>

    <!-- Rows -->
    <div class="divide-y divide-gray-200 dark:divide-gray-800">
        {#each dataStructure.variables as variable, i}
            <div class="grid grid-cols-12 items-center px-4 py-3.5 hover:bg-gray-50/50 dark:hover:bg-gray-800/30 transition-colors">
                
                <div class="col-span-5 font-medium text-sm text-gray-800 dark:text-gray-200 truncate pr-2" title={variable.name}>
                    {variable.name}
                </div>

                <div class="col-span-2 flex justify-center text-gray-400 dark:text-gray-500">
                    <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M14 5l7 7m0 0l-7 7m7-7H3"></path>
                    </svg>
                </div>

                <div class="col-span-5 pl-2">
                    <MultiSelect
                        id={`header_${variable.id}`}
                        title={``}
                        source={headerMappingOptions}
                        label=""
                        bind:target={headerMappings.mappings[i].headerMapping}
                        isMulti={false}
                        on:change={handleHeaderMappingChanged}
                        clearable={false}
                    />
                </div>

            </div>
        {/each}
    </div>

    <div class="flex items-center justify-center">
        <Modal />
        <button class="btn variant-filled-secondary" disabled={(!headerMappingValid || handlingSubmit)} on:click|preventDefault={prepareForSubmit}>Submit</button>
    </div>

    {#if handlingSubmit}
        <Spinner textCss="text-surface-800" label="Submitting your selected mappings"/>
    {/if}
{:catch error}
    <p>We encountered an error while loading the datastructure for your selected dataset: {error.message}</p>
{/await}

<div class="h-80"></div>

</Page>