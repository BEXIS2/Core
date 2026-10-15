<script lang="ts">
	import { ErrorMessage, notificationStore, notificationType, Page, pageContentLayoutType, positionType, Spinner, type TableConfig } from "@bexis2/bexis2-core-ui";
    import { matchingSelection } from '../../lib/stores/selectionStore';
    import { tailorDataset, genNewMatchFile, matchNextFile, deleteStep } from "./services";
    import type { StepEntryRow } from "./types";
    import type { ExternalApiMetadata, IApiOptions } from "$lib/types/types";
	import { goto } from "$app/navigation";
    import { matchingJobStore } from "./data";
    import TableOptions from "./TableOptions.svelte";
    import { Table } from '@bexis2/bexis2-core-ui';
	import { Modal, getModalStore } from '@skeletonlabs/skeleton';
	import ApiMatchingSelector from "./ApiMatchingSelector.svelte";
	import StepStatusCell from "./stepStatusCell.svelte";
	import StepMetricsCell from "./stepMetricsCell.svelte";
    import { load } from "./+page";

    let tailorLoading: boolean = false;
    let externalApiMetadata: ExternalApiMetadata
    let selectedApiOptions: IApiOptions
	const modalStore = getModalStore();
    
    let reloadKey: number = 0;
    $: promise = reloadKey ? load() : load();

    const tableConfig: TableConfig<StepEntryRow> = {						
		id: 'matchingJobRows',
		data: matchingJobStore,
		resizable: "columns",
		height: 300,
		fitToScreen: true,
		defaultPageSize: 20,
		pageSizes: [20, 50, 100],
        search: false,
		showColumnsMenu: true,
        columns: {
            stepStatus: {
                header: "Status",
                disableFiltering: true,
                instructions: {
                    renderComponent: StepStatusCell
                },
            },
            stepMetrics: {
                disableFiltering: true,
                header: "Metrics",
                instructions: {
                    renderComponent: StepMetricsCell
                },
            },
            stepQuickActions: {
                disableFiltering: true,
                exclude: true,
            }
        },
		optionsComponent: TableOptions
	};


	const tableActions = async (action: CustomEvent<{ row: StepEntryRow; type: string }>) => {
		const { type, row } = action.detail;
		switch (type) {
			case 'READ':
                matchingSelection.update(s => ({ ...s, stepId: row.stepStatus.id }));
                goto("/matchingresult");
				break;
            case 'DELETE':
                matchingSelection.update(s => ({ ...s, stepId: row.stepStatus.id }));
                const response = await deleteStep($matchingSelection.datasetId, $matchingSelection.versionId, $matchingSelection.stepId);
                if (!response.success) {
                    
                } else {
                    reloadKey += 1;
                    notificationStore.showNotification({
                        notificationType: notificationType.success,
                        message: `Step ${$matchingSelection.stepId} deleted succesfully!`
                    });
                }
			default:
				break;
		}
	};

    async function handleTailor() {
        tailorLoading = true;
        const response = await tailorDataset($matchingSelection.datasetId, $matchingSelection.versionId);

        if (!response.success) {
            tailorLoading = false;
        } else {
            goto("/tailorview");
        }
    }

    async function requestFileAndMatching() {
        // TODO: - apiIdentifier handling
        // TODO: - validation for api and options select -> disable request button if invalid
        const responseCreate = await genNewMatchFile($matchingSelection.datasetId, $matchingSelection.versionId, "CLB");
        if (!responseCreate.success) {
            return;
        }

        var stepId: number = responseCreate.data.data.stepId;

        if (stepId == undefined || stepId == null || stepId < 0) {
            console.error("Variable stepId could not be read from genNewMatchFile response: ", stepId);
            return;
        }


        console.log("Selected Api Options: ");
        console.log(selectedApiOptions)

        const responseMatch = await matchNextFile($matchingSelection.datasetId, $matchingSelection.versionId, stepId, selectedApiOptions);
        console.log(responseMatch);

        if (!responseMatch.success) {
            console.error("Error matching next file");
            reloadKey += 1;
            return;
        }

        matchingSelection.update(s => ({ ...s, stepId: responseMatch.data.data?.stepId }));

        // TODO: - enable EITHER reload or redirect
        // goto("/matchingresult");
        // reloadKey += 1;
    }

</script>

<Page 
	title="Progress Overview" 
	note=""
	contentLayoutType={pageContentLayoutType.center}
>

    <div class="flex items-center gap-x-1">
		<button class="btn variant-filled-primary cursor-default p-2 py-1 text-sm"><b>Dataset ID {$matchingSelection.datasetId}</b></button>
		<button class="btn variant-filled-success cursor-default p-2 py-1 text-sm"><b>Verion Nr {$matchingSelection.versionNr}</b></button>
		<button class="btn variant-filled-primary cursor-default p-2 py-1 text-sm"><b>Version ID {$matchingSelection.versionId}</b></button>
	</div>

    <h2 class="h2">Progress Overview</h2>

    {#await promise}
        <Spinner />
    {:then data}
        {#if !data.hasHeaderMappings}
            <p>This dataset does not seem to be initialized. Please go back to the Datasets Overview and start from scratch.</p>
        {:else}
            {#if !data.isTailored}
                {#if tailorLoading}
                    <Spinner textCss="text-surface-800" label="Waiting for tailoring to finish"/>
                {/if}
                <p>In this stage we go through your datasets latest version, and <b>copy</b> (tailor) <b>every unique scientific name</b> into a separate database table which will be used for <b>matching</b> and later linking back to your original dataset.
                    After that you will be redirected to a new page which shows these unique rows. There you can apply additional edits or datacleaning on the copied data. Your original data will <b>NOT</b> be changed at any stage and will remain fully functional. Click the button to start the process.</p>
                <div class="flex items-center justify-center">
                    <button class="btn variant-filled-primary" on:click|preventDefault={handleTailor}>Tailor Dataset</button>
                </div>
            {:else}
                {#if !data.hasMatchingProgress}
                    <p>No matching progress data available. Something went wrong.</p>
                {:else}
                    {#if data.matchingProgress.steps.length == 0}
                        <p>For this dataset, no matching request have been done to external APIs. Feel free to check or edit the current matching data or begin matching.</p>
                        <div class="flex items-center justify-center gap-x-2">
                            <button class="btn variant-filled-primary" title="Redirects you to a new page where you see all unique scientific names of your dataset (including matching results) and are able to apply changes." on:click|preventDefault={() => goto("/tailorview")}>View matching data</button>
                            <button class="btn variant-filled-secondary" on:click|preventDefault={requestFileAndMatching}>Request matching</button>
                        </div>
                    {:else}
                        <h3 class="h3">Your matching jobs</h3>

                        <div class="flex items-center justify-center">
                            <Table config={tableConfig} on:action={tableActions}/>
                            <Modal />
                        </div>
                    {/if}

                    <ApiMatchingSelector externalApiMetadata={data.externalApiMetadata} bind:selectedOptions={selectedApiOptions}></ApiMatchingSelector>
                {/if}
            {/if}
        {/if}
    {:catch error}
        <p>We had an unexpected error while loading the progress for your datasets matching jobs: {error.message}</p>
    {/await}

    
    <div class="h-80"></div>

</Page>