<script lang="ts">
	import { ErrorMessage, notificationStore, notificationType, Page, pageContentLayoutType, positionType, Spinner, type TableConfig } from "@bexis2/bexis2-core-ui";
    import { matchingSelection } from '../../lib/stores/selectionStore';
    import { tailorDataset, genNewMatchFile, matchNextFile, deleteStep, markStepFinished } from "./services";
    import type { ProgressOverview, StepEntryRow } from "./types";
    import type { ExternalApiMetadata, IApiOptions, ServiceResult } from "$lib/types/types";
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
    $: selectedApiOptions: console.log(selectedApiOptions);
	const modalStore = getModalStore();
    
    let reloadKey: number = 0;
    let promise: Promise<ProgressOverview>;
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
        let response: ServiceResult<any> | undefined = undefined;
		switch (type) {
			case 'READ':
                matchingSelection.update(s => ({ ...s, stepId: row.stepStatus.id }));
                goto("/matchingresult");
				break;
            case 'DELETE':
                matchingSelection.update(s => ({ ...s, stepId: row.stepStatus.id }));
                response = await deleteStep($matchingSelection.datasetId, $matchingSelection.versionId, $matchingSelection.stepId);
                if (!response.success) {
                    
                } else {
                    reloadKey += 1;
                    notificationStore.showNotification({
                        notificationType: notificationType.success,
                        message: `Step ${$matchingSelection.stepId} deleted succesfully!`
                    });
                }
            case 'FINISH':
                matchingSelection.update(s => ({ ...s, stepId: row.stepStatus.id }));
                response = await markStepFinished($matchingSelection.datasetId, $matchingSelection.versionId, $matchingSelection.stepId);
                if (!response.success) {

                } else {
                    reloadKey += 1;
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
        if (!selectedApiOptions || selectedApiOptions == undefined || !selectedApiOptions.type || selectedApiOptions.type == undefined) {
            throw Error("The selected api or options do not fit the required format");
        }

        const responseCreate = await genNewMatchFile($matchingSelection.datasetId, $matchingSelection.versionId, selectedApiOptions.type);
        if (!responseCreate.success) {
            return;
        } else {
            notificationStore.showNotification({
                notificationType: notificationType.success,
                message: `Succesfully generated your matching input file!`
            });
        }

        var stepId: number = responseCreate.data.data.stepId;

        if (stepId == undefined || stepId == null || stepId < 0) {
            console.error("Variable stepId could not be read from genNewMatchFile response: ", stepId);
            return;
        }

        const responseMatch = await matchNextFile($matchingSelection.datasetId, $matchingSelection.versionId, stepId, selectedApiOptions);
        console.log(responseMatch);

        if (!responseMatch.success) {
            console.error("Error matching next file");
            reloadKey += 1;
            return;
        } else {
            // external API failure
            if (!responseMatch.data.success) {
                notificationStore.showNotification({
                    notificationType: notificationType.error,
                    message: `The API you selected is not reachable at the moment. Please try again later. You can safely delete the matching step and try a different method.`
                });
                reloadKey += 1;
                return;
            // success
            } else {
                matchingSelection.update(s => ({ ...s, stepId: responseMatch.data.data?.stepId }));

                // TODO: - enable EITHER reload or redirect
                // goto("/matchingresult");
                // reloadKey += 1;
            }
        }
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
                    {#if data.matchingProgress.steps.length > 0}
                        <h3 class="h3">Your matching jobs</h3>

                        <div class="flex items-center justify-center">
                            <Table config={tableConfig} on:action={tableActions}/>
                            <Modal />
                        </div>
                    {:else}
                        <p>For this dataset, no matching request have been done to external APIs. Feel free to check or edit the current matching data or begin matching.</p>
                    {/if}

                    <div class="flex items-center justify-center pt-2 gap-x-2">
                        <button class="btn variant-filled-primary" title="Redirects you to a new page where you see all unique scientific names of your dataset (including matching results) and are able to apply changes." on:click|preventDefault={() => goto("/tailorview")}>View matching data</button>
                        <button class="btn variant-filled-secondary" title="Redirects you to the page where you can edit and match singular rows." on:click|preventDefault={() => goto('/namebased')}>Name based matching</button>
                    </div>

                    {#if !data.matchingProgress.steps || data.matchingProgress.steps.length === 0 || data.matchingProgress.steps[data.matchingProgress.steps.length - 1]?.finishedReview === true}
                        <div class="text-3xl pt-2">
                            Request matching
                        </div>

                        <div class="flex items-center justify-center">
                            <button class="btn variant-filled-secondary" title="Select the API and options you want to use for matching!" disabled={selectedApiOptions == undefined} on:click|preventDefault={requestFileAndMatching}>Request matching</button>
                        </div>

                        <ApiMatchingSelector externalApiMetadata={data.externalApiMetadata} bind:selectedOptions={selectedApiOptions}></ApiMatchingSelector>
                    {/if}
                {/if}
            {/if}
        {/if}
    {:catch error}
        <p>We had an unexpected error while loading the progress for your datasets matching jobs: {error.message}</p>
    {/await}

    
    <div class="h-80"></div>

</Page>