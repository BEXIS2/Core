
<script lang="ts">
	import type { AcceptNameSpeciesMatchingResult, SpeciesMatchingRow } from "$lib/types/types";
	import { acceptNameMatch } from "./services";
    import { matchingSelection } from '../../lib/stores/selectionStore';
	import { notificationStore, notificationType } from "@bexis2/bexis2-core-ui";

    export let results: SpeciesMatchingRow[];
    export let selectedRow: SpeciesMatchingRow;
    let inputRow: SpeciesMatchingRow;

    $: if (results) {
        inputRow = selectedRow;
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
        if (results.length < i + 1) {
            console.error(`Index: ${i} does not exist on results`);
            return;
        }

        let acceptedResultRow: SpeciesMatchingRow = results[i];
        let acceptedResult: AcceptNameSpeciesMatchingResult = buildAcceptedResult(acceptedResultRow);
        const response = await acceptNameMatch($matchingSelection.datasetId, $matchingSelection.versionId, acceptedResult);

        if (!response.success) {
            console.error(response.error);
        } else {
            notificationStore.showNotification({
                notificationType: notificationType.success,
                message: `Succesfully saved your accepted Result!`
            });
        }
    }

    function buildAcceptedResult(resultRow: SpeciesMatchingRow): AcceptNameSpeciesMatchingResult {
        let acceptedRow: AcceptNameSpeciesMatchingResult = {
            postgres_id: selectedRow.id,
            originalName: selectedRow.originalName,
            editedName: selectedRow.editedName,
            matchedName: resultRow.matchedName,
            status: resultRow.status,
            matchType: resultRow.matchType,
            matchRank: resultRow.matchRank,
            matchId: resultRow.matchId,
            matchAuthorship: resultRow.matchAuthorship,
            acceptedScientificName: resultRow.acceptedScientificName,
            acceptedId: resultRow.acceptedId,
            acceptedAuthorship: resultRow.acceptedAuthorship,
            taxonKingdom: resultRow.taxonKingdom,
            taxonPhylum: resultRow.taxonPhylum,
            taxonClass: resultRow.taxonClass,
            taxonOrder: resultRow.taxonOrder,
            taxonFamily: resultRow.taxonFamily,
            taxonGenus: resultRow.taxonGenus,
            timestampMatch: resultRow.timeStampMatch,
            matchSource: resultRow.matchSource,
            matchSourceVersion: resultRow.matchSourceVersion,
        };

        return acceptedRow;
    }
</script>
        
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
                {#each results as r, i}
                    <tr class="hover:bg-slate-50/60 transition-colors">
                        <!-- Column 1: Scientific Name & Authorship -->
                        <td class="py-3.5 px-4 align-top">
                            <div class="flex flex-col">
                                <span class="font-bold italic text-slate-900 text-base leading-snug">
                                    {r.originalName}
                                </span>
                                {#if r.matchAuthorship}
                                    <span class="text-xs text-slate-500 font-serif mt-0.5">
                                        {r.matchAuthorship}
                                    </span>
                                {/if}
                            </div>
                        </td>

                        <!-- Column 2: Rank & Nomenclature Code -->
                        <td class="py-3.5 px-4 align-top whitespace-nowrap">
                            <div class="flex flex-col items-start gap-1">
                                {#if r.matchRank}
                                    <span class="inline-block px-2 py-0.5 rounded text-xs font-medium border uppercase tracking-wide {getRankStyle(r.matchRank)}">
                                        {r.matchRank}
                                    </span>
                                {/if}
                            </div>
                        </td>

                        <!-- Column 3: Taxonomic Hierarchy (Single Column inline badges) -->
                        <td class="py-3.5 px-4 align-top">
                            <div class="flex flex-wrap items-center gap-1">
                                <div class="flex items-center gap-1">
                                    {#if r.taxonGenus}
                                        <span 
                                            class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle('GENUS')}"
                                        >
                                            <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                GENUS:
                                            </span>
                                            <span class="italic">{r.taxonGenus}</span>
                                        </span>

                                        <span class="text-slate-300 text-xs select-none">›</span>
                                    {/if}
                                    
                                    {#if r.taxonFamily}
                                        <span 
                                            class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle('FAMILY')}"
                                        >
                                            <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                FAMILY:
                                            </span>
                                            <span class="italic">{r.taxonFamily}</span>
                                        </span>

                                        <span class="text-slate-300 text-xs select-none">›</span>
                                    {/if}

                                    {#if r.taxonOrder}
                                        <span 
                                            class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle('ORDER')}"
                                        >
                                            <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                ORDER:
                                            </span>
                                            <span class="italic">{r.taxonOrder}</span>
                                        </span>

                                        <span class="text-slate-300 text-xs select-none">›</span>
                                    {/if}

                                    {#if r.taxonClass}
                                        <span 
                                            class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle('CLASS')}"
                                        >
                                            <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                CLASS:
                                            </span>
                                            <span class="italic">{r.taxonClass}</span>
                                        </span>

                                        <span class="text-slate-300 text-xs select-none">›</span>
                                    {/if}

                                    {#if r.taxonPhylum}
                                        <span 
                                            class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle('PHYLUM')}"
                                        >
                                            <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                PHYLUM:
                                            </span>
                                            <span class="italic">{r.taxonPhylum}</span>
                                        </span>

                                        <span class="text-slate-300 text-xs select-none">›</span>
                                    {/if}

                                    {#if r.taxonKingdom}
                                        <span 
                                            class="inline-flex items-center gap-1 px-2 py-0.5 rounded text-xs border font-medium {getRankStyle('KINGDOM')}"
                                        >
                                            <span class="text-[9px] font-bold opacity-60 uppercase font-mono">
                                                KINGDOM:
                                            </span>
                                            <span class="italic">{r.taxonKingdom}</span>
                                        </span>
                                    {/if}
                                </div>
                            </div>
                        </td>

                        <!-- Column 4: Status Pill -->
                        <td class="py-3.5 px-4 align-top text-right whitespace-nowrap">
                            {#if r.status}
                                <span class="inline-block px-2.5 py-1 rounded-full text-xs font-semibold border tracking-wide uppercase {getStatusStyle(r.status)}">
                                    {r.status.replace('_', ' ')}
                                </span>
                            {/if}
                        </td>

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
