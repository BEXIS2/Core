<script lang="ts">
	import { MultiSelect } from "@bexis2/bexis2-core-ui";
	import type { nameApiOption } from "./types";

export let selectedApiOption: nameApiOption

let nameApiOptions: nameApiOption[] = [
    {
        value: 'name_clb',
        label: 'Checklistbank'
    },
    {
        value: 'internal',
        label: 'BEXIS2 Internal Matching'
    }
]


</script>

<MultiSelect
    id="apiSelector"
    label="Api Selector"
    title="Api Selector"
    source={nameApiOptions}
    bind:target={selectedApiOption}
    clearable={false}
    complexTarget={true}
    complexSource={true}
    isMulti={false}
/>