// global types

export interface MappingEntry {
    variableId: number,
    variableName: string,
    headerMapping: string
}

export interface HeaderMappings {
    datastructureId: number,
    datasetId: number,
    mappings: MappingEntry[],
}

export interface StepEntry {
    id: number,
    apiIdentifier: string,
    matchSource: string,
    numRows: number,
    inputFileName: string,
    resultFileName: string,
    jobKey: string,
    downloadLink: string,
    timeStamp: string,
    done: boolean,
    jobStatus: string,
    finishedReview: boolean,
}

export interface MatchingProgress {
    datasetId: number,
    numRowsGlobal: number,
    steps: StepEntry[],
}

// this is a helper for typing response content correctly
// success false indicates that either the response failed or the whole request failed
export type ServiceResult<T> = 
    | { success: true, data: T }
    | { success: false, error: Error };

export interface MatchingFileStatus {
    fileExists: boolean,
    markerExists: boolean,
    markerStale: boolean,
    markerStart: string,
    step: StepEntry,
    jobStatus: string,
}

export type SpeciesMatchingRow = {
    // database row id in postgres
    postgres_id: number,
    // indexedDB key
    __id: number,
    // original unchanged name (used for matching if EditedName is empty, and for display purposes)
    originalName: string,
    // helper to apply data cleaning and better overview (field itself does not exist in db)
    cleanedName: string,
    // edited name after data cleaning + manual corrections (used for matching)
    editedName: string,
    // indicates whether the match has been confirmed by the user
    confirmedByUser: boolean,
    // unique identifier of the matched name in the external source (e.g. GBIF taxon ID)
    matchId: string,
    // matched name from the external source (the result)
    matchedName: string,
    // authorship of the matched name
    matchAuthorship: string,
    // taxonomic rank of the matched name (e.g. species, genus, etc.)
    matchRank: string,
    // type of the match (e.g. exact, fuzzy, etc.)
    matchType: string,
    // taxonomic status of the matched name (e.g. accepted, synonym, etc.)
    status: string,
    // accepted name if (for example) the matched name is a synonym
    acceptedScientificName: string,
    // unique identifier of the accepted name in the external source (e.g. GBIF taxon ID)
    acceptedId: string,
    // authorship of the accepted name
    acceptedAuthorship: string,
    // higher classification of the matched name (e.g. kingdom, phylum, class, order, family, genus)
    taxonKingdom: string,
    taxonPhylum: string,
    taxonClass: string,
    taxonOrder: string,
    taxonFamily: string,
    taxonGenus: string,
    // source of the match (e.g. Catalogue of Life, GBIF, etc.)
    matchSource: string,
    // version of the source used for matching
    matchSourceVersion: string,
    // timestamp of the match (can vary by hours due to processing and queue times on different APIs)
    timeStampMatch: string
}

export interface GenericMatchingResult {
    original_ID: string,
    __id: number,
    original_scientificName: string,
    scientificName: string,
    original_rank?: string,
    original_kingdom?: string,
    original_authorship?: string,
    matchType?: string,
    matchIssues?: string,
    id: string,
    rank?: string,
    authorship?: string,
    status?: string,
    acceptedID?: string,
    acceptedScientificName?: string,
    acceptedAuthorship?: string,
    kingdom?: string,
    phylum?: string,
    class?: string,
    order?: string,
    family?: string,
    genus?: string,
    classification?: string,
}

export interface CLBMatchingResult {
    original_ID: string,
    original_scientificName: string,
    original_rank: string,
    original_kingdom: string,
    original_authorship: string,
    matchType: string,
    matchIssues: string,
    id: string,
    rank: string,
    scientificName: string,
    authorship: string,
    status: string,
    acceptedID: string,
    acceptedScientificName: string,
    acceptedAuthorship: string,
    kingdom: string,
    phylum: string,
    class: string,
    order: string,
    family: string,
    genus: string,
    classification: string,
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

export type AcceptMatchesRequest = {
    datasetId: number,
    versionId: number,
    stepId: number,
    matchIds: (string | undefined)[]
}


// Selectable api metadata/options provided by the backend
export interface SourceKeyInfoItem {
  sourceKey: string;
  title: string;
  alias: string;
}

export interface ExternalApiSource {
  apiLabel: string;
  sourceKeyInfo: SourceKeyInfoItem[];
}

export interface ExternalApiMetadata {
  clb: ExternalApiSource;
}

// apiOptions types that are actually send as a payload together with a file Matching request
export interface ClbOptions {
    type: 'clb';
    sourceKey: string;
}

export interface GbifOptions {
    type: 'gbif';
    parameter1: string;
    parameter2: string;
}

// Representing the IApiOptions interface as a Union type
export type IApiOptions = ClbOptions | GbifOptions

// possible name matching result types
export type NameMatchingResult = ClbNameMatchingResult | SpeciesMatchingRow[]