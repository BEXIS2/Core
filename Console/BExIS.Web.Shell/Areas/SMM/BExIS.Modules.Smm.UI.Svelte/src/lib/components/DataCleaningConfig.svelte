<script lang="ts">
	import type { DataCleaningConfig } from "$lib/types/types";
    import { SlideToggle } from "@skeletonlabs/skeleton";

    export let cleanConfig: DataCleaningConfig;
    export let processingDataCleaning: boolean;
    export let toggleDataCleaning: () => Promise<void>;

    // Bulk toggle function
    async function setAllToggles(to: boolean) {
        // small optimization to prevent unnecessary cleaning toggles
        if (to) {
            if (Object.values(cleanConfig).every((conf) => conf.apply)) {
                return;
            }
        } else {
            if (Object.values(cleanConfig).every((conf) => !conf.apply)) {
                return;
            }
        }

        // 1. Mutate all properties
        Object.values(cleanConfig).forEach((conf) => {
            conf.apply = to;
        });

        cleanConfig = cleanConfig;

        // 3. Run processing function exactly ONCE
        await toggleDataCleaning();
    }

</script>

<div class="text-3xl">Data cleaning config</div>
<button class="btn variant-filled-error"
    disabled={processingDataCleaning}
    on:click|preventDefault={() => setAllToggles(false)}
>
    Toggle all off
</button>

<button class="btn variant-filled-success"
    disabled={processingDataCleaning}
    on:click|preventDefault={() => setAllToggles(true)}
>
    Toggle all on
</button>
<div class="grid grid-cols-3 gap-x-14 gap-y-1">
    {#each Object.entries(cleanConfig) as [key, conf]}
    <!-- svelte-ignore a11y-no-static-element-interactions -->
    <button 
    class="btn variant-ghost-primary flex items-center justify-between p-3 border border-slate-300 dark:border-slate-700 rounded-lg hover:bg-slate-50 dark:hover:bg-slate-800 transition-colors cursor-pointer select-none"
    title={conf.description}
    disabled={processingDataCleaning}
    on:click={() => {
        conf.apply = !conf.apply;
        toggleDataCleaning();
    }}
    >
        <span class="flex items-center gap-x-2">
            <!-- svelte-ignore a11y-click-events-have-key-events -->
            <!-- svelte-ignore a11y-no-static-element-interactions -->
            <div class="flex items-center" on:click|stopPropagation>
                <SlideToggle name={conf.label} disabled={processingDataCleaning} bind:checked={conf.apply} on:change={toggleDataCleaning}></SlideToggle>
            </div>
            {conf.label}
        </span>
    </button>
    {/each}
</div>