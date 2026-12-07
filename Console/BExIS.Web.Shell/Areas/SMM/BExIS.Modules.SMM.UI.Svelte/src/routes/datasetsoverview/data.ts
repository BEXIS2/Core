import { writable } from 'svelte/store';

export type SpeciesDatasetsVersionInfo = {
    versionId: number,
    versionNr: number,
    timestamp: string,
    versionType: string,
    versionName: string,
    hasMatchingProgress: boolean,
    hasHeaderMappings: boolean,
}

export type SpeciesDatasetsInfo = {
    id: number,
    dataStructureId: number,
    title: string,
    abstract: string,
    isTabular: boolean,
    metadataComplete: boolean,
    hasMatchingProgress: boolean,
    hasHeaderMappings: boolean,
    versions: SpeciesDatasetsVersionInfo[]
}

export type DisplayDatasetVersion = {
    id: number,
    dataStructureId: number,
    title: string,
    abstract: string,
    isTabular: boolean,
    metadataComplete: boolean,
    timestamp: string,
    versionType: string,
    versionName: string,
    hasMatchingProgress: boolean,
    hasHeaderMappings: boolean,
    versionId: number,
    versionNr: number,
}

let datasetRows: DisplayDatasetVersion[] = [

]


export let datasetsStore = writable<DisplayDatasetVersion[]>(datasetRows);