
<script lang="ts">
	import type { AcceptNameSpeciesMatchingResult, SpeciesMatchingRow } from "$lib/types/types";
	import { acceptNameMatch } from "./services";
    import { matchingSelection } from '../../lib/stores/selectionStore';
	import type { ClbNameMatchingResult, ClbNameUsage } from "./types";
	import { notificationStore, notificationType } from "@bexis2/bexis2-core-ui";

    export let results: ClbNameMatchingResult;
    export let selectedRow: SpeciesMatchingRow;
    let inputRow: SpeciesMatchingRow;

    $: if (results) {
        inputRow = selectedRow;
        console.log("INPUTROW:");
        console.log(inputRow);
    }

    /**
     * Map taxonomic ranks to soft, distinctive color schemes
     */
    function getRankStyle(rank: string) {
        const r = (rank || '').toUpperCase();
        switch (r) {
            case 'KINGDOM': return 'bg-purple-50 text-purple-700 border-purple-200';
            case 'PHYLUM':
            case 'DIVISION': return 'bg-indigo-50 text-indigo-700 border-indigo-200';
            case 'CLASS': return 'bg-blue-50 text-blue-700 border-blue-200';
            case 'ORDER': return 'bg-teal-50 text-teal-700 border-teal-200';
            case 'FAMILY': return 'bg-emerald-50 text-emerald-700 border-emerald-200';
            case 'GENUS': return 'bg-amber-50 text-amber-700 border-amber-200';
            case 'SPECIES': return 'bg-rose-50 text-rose-700 border-rose-200';
            default: return 'bg-slate-50 text-slate-700 border-slate-200';
        }
    }

    /**
     * Map usage status to badge colors
     */
    function getStatusStyle(status: string) {
        const s = (status || '').toUpperCase();
        if (s === 'ACCEPTED') {
            return 'bg-emerald-50 text-emerald-700 border-emerald-200';
        } else if (s.includes('SYNONYM')) {
            return 'bg-amber-50 text-amber-700 border-amber-200';
        } else if (s.includes('PROVISIONALLY')) {
            return 'bg-sky-50 text-sky-700 border-sky-200';
        }
        return 'bg-slate-50 text-slate-600 border-slate-200';
    }

    async function acceptResult(i: number) {
        if (!results) return;

        let acceptedResultRow: ClbNameUsage;
        if (i == -1) {
            acceptedResultRow = results.usage;
        } else {
            if (results.alternatives?.length) {
                if (results.alternatives?.length < i + 1) {
                    console.error(`Index: ${i} does not exist on results`);
                    return;
                }
            } else {
                console.error('CLB result alternatives do not exist');
                return;
            }

            acceptedResultRow = results.alternatives[i];
        }

        let acceptedResult: AcceptNameSpeciesMatchingResult = buildAcceptedResult(acceptedResultRow);
        const response = await acceptNameMatch($matchingSelection.datasetId, $matchingSelection.versionId, acceptedResult);

        if (!response.success) {
            console.error(response.error);
        } else {
            console.log(response);
            notificationStore.showNotification({
                notificationType: notificationType.success,
                message: `Succesfully saved your accepted Result!`
            });
        }
    }

    function getTaxonRankFromClassification(resultRow: ClbNameUsage, targetRank: "kingdom"|"phylum"|"class"|"order"|"family"|"genus"): string {
        const found = resultRow.classification.find(item => item.rank === targetRank);
        return found?.name ?? "";
    }

    function buildAcceptedResult(resultRow: ClbNameUsage): AcceptNameSpeciesMatchingResult {
        // @ts-expect-error (do not set fields we can not assign)
        let acceptedRow: AcceptNameSpeciesMatchingResult = {
            postgres_id: inputRow.id, // actual backend database id
            originalName: inputRow.originalName,
            editedName: inputRow.editedName,
            matchId: resultRow.id,
            matchedName: resultRow.name,
            matchAuthorship: resultRow.authorship,
            matchRank: resultRow.rank,
            matchType: "",
            status: resultRow.status,
            taxonKingdom: getTaxonRankFromClassification(resultRow, "kingdom"),
            taxonPhylum: getTaxonRankFromClassification(resultRow, "phylum"),
            taxonClass: getTaxonRankFromClassification(resultRow, "class"),
            taxonOrder: getTaxonRankFromClassification(resultRow, "order"),
            taxonFamily: getTaxonRankFromClassification(resultRow, "family"),
            taxonGenus: getTaxonRankFromClassification(resultRow, "genus"),
            // TODO:
            // matchSource,
        }

        return acceptedRow;
    }
</script>

{#if results}
    {#if results.match}
        <p class="text-xs sm:text-sm font-medium text-green-500 dark:text-green-300">
            Match succesful - Showing the best match at the top and all possible alternatives below.
        </p>
    {:else}
        <p class="text-xs sm:text-sm font-medium text-green-500 dark:text-green-300">
            No Match - Showing only alternatives.
        </p>
    {/if}
{/if}
        
<div class="w-full overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xs">
    <table class="w-full text-left border-collapse">
        <thead>
            <tr class="bg-slate-50/80 border-b border-slate-200 text-xs font-semibold text-slate-500 uppercase tracking-wider">
                <th class="py-3 px-4">Name & Author</th>
                <th class="py-3 px-4">Rank & Code</th>
                <th class="py-3 px-4">Taxonomic Hierarchy</th>
                <th class="py-3 px-4 text-right">Status</th>
                <th class="py-3 px-4 text-right"></th>
            </tr>
        </thead>
        <tbody class="divide-y divide-slate-100 text-sm">
            {#if results}
                    {#if results.usage}
                    <tr class="hover:bg-slate-50/60 transition-colors">
                        <!-- Column 1: Scientific Name & Authorship -->
                        <td class="py-3.5 px-4 align-top">
                            <div class="flex flex-col">
                                <span class="font-bold italic text-slate-900 text-base leading-snug">
                                    {results.usage.name}
                                </span>
                                {#if results.usage.authorship}
                                    <span class="text-xs text-slate-500 font-serif mt-0.5">
                                        {results.usage.authorship}
                                    </span>
                                {/if}
                            </div>
                        </td>

                        <!-- Column 2: Rank & Nomenclature Code -->
                        <td class="py-3.5 px-4 align-top whitespace-nowrap">
                            <div class="flex flex-col items-start gap-1">
                                {#if results.usage.rank}
                                    <span class="inline-block px-2 py-0.5 rounded text-xs font-medium border uppercase tracking-wide {getRankStyle(results.usage.rank)}">
                                        {results.usage.rank}
                                    </span>
                                {/if}
                                {#if results.usage.code}
                                    <span class="text-[10px] font-mono text-slate-400">
                                        {results.usage.code}
                                    </span>
                                {/if}
                            </div>
                        </td>

                        <!-- Column 3: Taxonomic Hierarchy (Single Column inline badges) -->
                        <td class="py-3.5 px-4 align-top">
                            {#if results.usage.classification && results.usage.classification.length > 0}
                                <div class="flex flex-wrap items-center gap-1">
                                    {#each results.usage.classification as taxon, index}
                                        {#if taxon.rank == 'kingdom' || taxon.rank == 'phylum' || taxon.rank == 'class' || taxon.rank == 'family' || taxon.rank == 'order' || taxon.rank == 'genus'}
                                            <div class="flex items-center gap-1">
                                                <span 
                                                    class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle(taxon.rank)}"
                                                    title="{taxon.rank}: {taxon.name} {taxon.authorship || ''}"
                                                >
                                                    <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                        {taxon.rank.substring(0, 3)}:
                                                    </span>
                                                    <span class="italic">{taxon.name}</span>
                                                </span>

                                                {#if index < results.usage.classification.length - 1 && taxon.rank != 'kingdom'}
                                                    <span class="text-slate-300 text-xs select-none">›</span>
                                                {/if}
                                            </div>
                                        {/if}
                                    {/each}
                                </div>
                            {:else}
                                <span class="text-xs text-slate-400 italic">No lineage available</span>
                            {/if}
                        </td>

                        <!-- Column 4: Status Pill -->
                        <td class="py-3.5 px-4 align-top text-right whitespace-nowrap">
                            {#if results.usage.status}
                                <span class="inline-block px-2.5 py-1 rounded-full text-xs font-semibold border tracking-wide uppercase {getStatusStyle(results.usage.status)}">
                                    {results.usage.status.replace('_', ' ')}
                                </span>
                            {/if}
                        </td>

                        <!-- Column 5: Accept result button -->
                        <td class="py-3.5 px-4 align-top text-right whitespace-nowrap">
                            <button 
                                class="btn variant-outline-tertiary"
                                title="Accept this result as a match for your original name."
                                on:click={() => acceptResult(-1)}
                            >
                                Accept
                            </button>
                        </td>
                    </tr>
                    {/if}
                    {#if results.alternatives}
                        {#each results.alternatives as alt, i}
                            <tr class="hover:bg-slate-50/60 transition-colors">
                                <!-- Column 1: Scientific Name & Authorship -->
                                <td class="py-3.5 px-4 align-top">
                                    <div class="flex flex-col">
                                        <span class="font-bold italic text-slate-900 text-base leading-snug">
                                            {alt.name}
                                        </span>
                                        {#if alt.authorship}
                                            <span class="text-xs text-slate-500 font-serif mt-0.5">
                                                {alt.authorship}
                                            </span>
                                        {/if}
                                    </div>
                                </td>

                                <!-- Column 2: Rank & Nomenclature Code -->
                                <td class="py-3.5 px-4 align-top whitespace-nowrap">
                                    <div class="flex flex-col items-start gap-1">
                                        {#if alt.rank}
                                            <span class="inline-block px-2 py-0.5 rounded text-xs font-medium border uppercase tracking-wide {getRankStyle(alt.rank)}">
                                                {alt.rank}
                                            </span>
                                        {/if}
                                        {#if alt.code}
                                            <span class="text-[10px] font-mono text-slate-400">
                                                {alt.code}
                                            </span>
                                        {/if}
                                    </div>
                                </td>

                                <!-- Column 3: Taxonomic Hierarchy (Single Column inline badges) -->
                                <td class="py-3.5 px-4 align-top">
                                    {#if alt.classification && alt.classification.length > 0}
                                        <div class="flex flex-wrap items-center gap-1">
                                            {#each alt.classification as taxon, index}
                                                {#if taxon.rank == 'kingdom' || taxon.rank == 'phylum' || taxon.rank == 'class' || taxon.rank == 'family' || taxon.rank == 'order' || taxon.rank == 'genus'}
                                                    <div class="flex items-center gap-1">
                                                        <span 
                                                            class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle(taxon.rank)}"
                                                            title="{taxon.rank}: {taxon.name} {taxon.authorship || ''}"
                                                        >
                                                            <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                                {taxon.rank.substring(0, 3)}:
                                                            </span>
                                                            <span class="italic">{taxon.name}</span>
                                                        </span>

                                                        {#if index < alt.classification.length - 1 && taxon.rank != 'kingdom'}
                                                            <span class="text-slate-300 text-xs select-none">›</span>
                                                        {/if}
                                                    </div>
                                                {/if}
                                            {/each}
                                        </div>
                                    {:else}
                                        <span class="text-xs text-slate-400 italic">No lineage available</span>
                                    {/if}
                                </td>

                                <!-- Column 4: Status Pill -->
                                <td class="py-3.5 px-4 align-top text-right whitespace-nowrap">
                                    {#if alt.status}
                                        <span class="inline-block px-2.5 py-1 rounded-full text-xs font-semibold border tracking-wide uppercase {getStatusStyle(alt.status)}">
                                            {alt.status.replace('_', ' ')}
                                        </span>
                                    {/if}
                                </td>

                                <!-- Column 5: Accept result button -->
                                <td class="py-3.5 px-4 align-top text-right whitespace-nowrap">
                                    <button 
                                        class="btn variant-outline-tertiary"
                                        title="Accept this result as a match for your original name."
                                        on:click={() => acceptResult(i)}
                                    >
                                        Accept
                                    </button>
                                </td>
                            </tr>
                        {/each}
                    {/if}
            {:else}
                <tr>
                    <td colspan="4" class="py-8 px-4 text-center text-sm text-slate-400">
                        No biological name results match your query.
                    </td>
                </tr>
            {/if}
        </tbody>
    </table>
</div>
