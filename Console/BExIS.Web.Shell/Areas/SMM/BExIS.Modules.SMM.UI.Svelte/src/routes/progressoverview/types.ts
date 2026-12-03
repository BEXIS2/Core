import type { HeaderMappings, MatchingProgress } from "$lib/types/types"
import type { ExternalApiMetadata } from "$lib/types/types"

export interface ProgressOverview {
    success: boolean,
    hasHeaderMappings: boolean,
    hasMatchingProgress: boolean,
    isTailored: boolean,
    headerMappings: HeaderMappings,
    matchingProgress: MatchingProgress,
    externalApiMetadata: ExternalApiMetadata
}

export interface StepStatus {
    id: number,
    done: boolean,
    inputFileName: string,
    resultFileName: string,
    apiIdentifier: string,
    matchSource: string,
    jobKey: string,
    jobStatus: string,
    finishedReview: boolean,
}

export interface StepMetrics {
    numRows: number,
    timeStamp: string
}

export interface StepQuickActions {
    downloadLink: string,
    jobKey: string
}

export interface StepEntryRow {
    stepStatus: StepStatus,
    stepMetrics: StepMetrics,
    stepQuickActions: StepQuickActions
}