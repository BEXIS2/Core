<script lang="ts">
	import type { ExternalApiMetadata, SourceKeyInfoItem, ClbOptions, GbifOptions, IApiOptions } from "$lib/types/types";
	import { MultiSelect } from "@bexis2/bexis2-core-ui";


    export let externalApiMetadata: ExternalApiMetadata;
    let selectedApiOption: string = "";
    let selectedMetaOption: string = "";
    
    const createDefaultClb = (): ClbOptions => ({
        type: 'clb',
        sourceKey: ''
    });
    
    const createDefaultGbif = (): GbifOptions => ({
        type: 'gbif',
        parameter1: '',
        parameter2: ''
    });
    
    export let selectedOptions: IApiOptions;
    
    
    interface MultiSelectOption {
        value: string, label: string
    }

    $: apiSelectOptions = Object.entries(externalApiMetadata || {}).map(([key, value]) => {
        console.log(`Key: ${key} || Value: ${JSON.stringify(value)}`);
        return {
            value: key,
            label: value.apiLabel
        };
    });

    $: metaDataSelectOptions = (externalApiMetadata?.clb?.sourceKeyInfo || []).map((item: SourceKeyInfoItem): MultiSelectOption => {
        return {
            value: item.sourceKey,
            label: `(${item.sourceKey}) ${item.title} ${item.alias}`
        }
    })

    // TODO: - only for testing purposes (only works with CLB), abstract this later
    function testHandleMetaOptionsChange(e: CustomEvent<any>) {
        const value: string = e.detail.value;
        var testOptions = createDefaultClb();
        testOptions.sourceKey = e.detail.value;

        selectedOptions = testOptions;
	}
</script>


{#if apiSelectOptions.length > 0}
        <MultiSelect
            id="apiSelector"
            label="Api Selector"
            title="Api Selector"
            source={apiSelectOptions}
            bind:target={selectedApiOption}
            clearable={false}
            complexTarget={true}
            complexSource={true}
            isMulti={false}
        />

        <MultiSelect
            id="clbSourceSelector"
            label="Select source dataset"
            title="Select source dataset"
            source={metaDataSelectOptions}
            bind:target={selectedMetaOption}
            clearable={false}
            complexTarget={true}
            complexSource={true}
            on:change={testHandleMetaOptionsChange}
            isMulti={false}
        />
{/if}