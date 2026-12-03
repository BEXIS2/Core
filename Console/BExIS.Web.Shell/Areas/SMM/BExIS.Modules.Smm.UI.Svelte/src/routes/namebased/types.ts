import type { SpeciesMatchingRow } from "$lib/types/types"

export type nameApiOption = {
    value: string,
    label: string
}

export interface ClbNameUsageClassification {
    id: string,
    name: string,
    authorship: string,
    rank: string,
    code: string,
    status: string,
    namesIndexId: number,
    sectorKey: number,
    label: string,
    parentId: string,
    labelHtml: string,
} 

export interface ClbNameUsage {
    id: string,
    name: string,
    authorship: string,
    rank: string,
    code: string,
    status: string,
    namesIndexId: number,
    sectorKey: number,
    classification: ClbNameUsageClassification[],
    label: string,
    parentId: string,
    labelHtml: string,
}

export interface ClbNameOriginal {
    name: string,
    status: string,
    label: string,
    labelHtml: string,
}

export interface ClbNameMatchingResult {
    usage: ClbNameUsage,
    sectorKey: number,
    type: string,
    alternatives?: ClbNameUsage[],
    original: ClbNameOriginal,
    id: string,
    match: boolean
}


// possible name matching result types
export type NameMatchingResult = ClbNameMatchingResult | SpeciesMatchingRow[]