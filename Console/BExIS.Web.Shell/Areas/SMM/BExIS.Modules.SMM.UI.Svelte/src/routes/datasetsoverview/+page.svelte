<script lang="ts">
    import Fa from 'svelte-fa';
	import { ErrorMessage, Page, pageContentLayoutType, positionType, Spinner, type TableConfig } from "@bexis2/bexis2-core-ui";
    import { onMount } from "svelte";
    import { loadSpeciesDatasetsInfo } from "./services";
    import { type SpeciesDatasetsInfo, type DisplayDatasetVersion } from "./data";
    import { datasetsStore } from "./data";
	import { Table } from '@bexis2/bexis2-core-ui';
    import ResultTableOptions from "./ResultTableOptions.svelte";
	import { Modal, filter, getModalStore } from '@skeletonlabs/skeleton';
    import { get } from "svelte/store";
	import { faEye, faPlus } from "@fortawesome/free-solid-svg-icons";
    import { matchingSelection } from '../../lib/stores/selectionStore';
	import { goto } from '$app/navigation';

	const modalStore = getModalStore()
    let datasetInfo: SpeciesDatasetsInfo[];
    let displayDatasetInfo: DisplayDatasetVersion[] = [];

    async function load() {
        const response = await loadSpeciesDatasetsInfo();
        if (!response.success) {
            throw response.error;
        }

        var responseData: SpeciesDatasetsInfo[] = response.data;

        console.log(responseData);
        var filteredData: SpeciesDatasetsInfo[] = responseData.filter(item => 
            item.isTabular === true && item.metadataComplete === true
        );

        
        filteredData.forEach(item => {
            item.versions.forEach(versionItem => {
                displayDatasetInfo.push({
                    id: item.id,
                    dataStructureId: item.dataStructureId,
                    title: item.title,
                    abstract: item.abstract,
                    isTabular: item.isTabular,
                    metadataComplete: item.metadataComplete,
                    timestamp: versionItem.timestamp,
                    versionType: versionItem.versionType,
                    versionName: versionItem.versionName,
                    hasMatchingProgress: versionItem.hasMatchingProgress,
                    hasHeaderMappings: versionItem.hasHeaderMappings,
                    versionId: versionItem.versionId,
                    versionNr: versionItem.versionNr,
                })
            });
        });

        datasetsStore.update(() => {
            return displayDatasetInfo;
        });
    }

	const tableActions = (action: CustomEvent<{ row: DisplayDatasetVersion; type: string }>) => {
		const { type, row } = action.detail;
		switch (type) {
            // select (datasetId + versionId) as an identifier of which data to match
            // redirect user to assign header mappings
			case 'BEGIN':
                matchingSelection.update(s => ({ datasetId: row.id, datastructureId: row.dataStructureId, versionId: row.versionId, versionNr: row.versionNr }));
                goto("/headermapping");
				break;

            // select (datasetId + versionId) as an identifier of which data to match
            // redirect user to progress overview
            case 'CONTINUE':
                matchingSelection.update(s => ({ datasetId: row.id, datastructureId: row.dataStructureId, versionId: row.versionId, versionNr: row.versionNr }));
                goto("/progressoverview");
                break;

			default:
				break;
		}
	};


    const tableConfig: TableConfig<DisplayDatasetVersion> = {						
		id: 'resultRows',						
		data: datasetsStore,
		resizable: "columns",
		height: 700,
		fitToScreen: true,
		defaultPageSize: 50,
		pageSizes: [20, 50, 100],
		showColumnsMenu: true,
        columns: {
            id: {
                header: "Dataset ID"
            },
            metadataComplete: {
                disableFiltering: true,
                exclude: true
            },
            isTabular: {
                disableFiltering: true,
                exclude: true
            },
            hasMatchingProgress: {
                disableFiltering: true,
                exclude: true
            },
            dataStructureId: {
                exclude: true
            },
            versionId: {
                exclude: true
            },
            timestamp: {
                exclude: true
            },
            versionType: {
                exclude: true
            },
            versionName: {
                exclude: true
            }
        },
		optionsComponent: ResultTableOptions
	};


</script>

<Page 
	title="Datasets Overview" 
	note=""
	contentLayoutType={pageContentLayoutType.center}
>

    <h2 class="h2">Datasets Overview</h2>

    <p>This page gives an overview of all your datasets and their respective matching progress. This matching process is bound to a specific dataset version (shown by the column <b>VersionNr</b>). Currently only tabular datasets with complete metadata are shown!</p>
    <p class="">If there is an Eye <span class="inline-flex"><Fa class="px-2" icon={faEye} /></span> icon at the end of the row, the dataset matching has already been started. Click it to get an overview and continue the process as you wish.</p>
    <p class="">If there is a Plus <span class="inline-flex self-center"><Fa class="px-2" icon={faPlus} /></span> icon, no matching has been started. Click it to start a fresh matching process on this dataset version. Keep in mind that a new matching process right now can only be started with the latest version of a dataset.</p>

    {#await load()}
        <Spinner textCss="text-surface-800" label="Loading content and preparing dataset info"/>
    {:then data} 
        <div class="flex items-center justify-center">
            <Table config={tableConfig} on:action={tableActions}/>
        </div>
    {:catch error}
        <p>We encountered an error while loading the overview for your datasets: {error.message}</p>
    {/await}

    <div class="h-80"></div>

</Page>