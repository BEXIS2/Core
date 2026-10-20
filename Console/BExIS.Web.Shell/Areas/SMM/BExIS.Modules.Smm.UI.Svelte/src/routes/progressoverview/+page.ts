import { matchingJobStore } from "./data";
import { loadDatasetProgress } from "./services";
import type { ProgressOverview, StepEntryRow } from "./types";
import { matchingSelection } from '../../lib/stores/selectionStore';
import { get } from "svelte/store";
import type { StepEntry } from "$lib/types/types";

export async function load(): Promise<ProgressOverview> {
    const selection = get(matchingSelection);
    const datasetId = selection?.datasetId;
    const versionId = selection?.versionId;

    var response = await loadDatasetProgress(datasetId, versionId);
    if (!response.success) {
        throw response.error;
    } else {
        console.log(response.data);
        let stepEntries: StepEntry[] = response.data?.matchingProgress?.steps;
        if (stepEntries) {
            let stepEntryRows: StepEntryRow[] = transformStepEntries(stepEntries);
            matchingJobStore.update(() => {
                return stepEntryRows;
            });
        }
        return response.data;
    }
}

function transformStepEntries(entries: StepEntry[]): StepEntryRow[] {
    return entries.map(({ 
        id, 
        done, 
        inputFileName, 
        resultFileName, 
        apiIdentifier, 
        matchSource, 
        numRows, 
        timeStamp, 
        downloadLink, 
        jobKey,
        jobStatus,
        finishedReview,
    }) => ({
        stepStatus: {
            id,
            done,
            inputFileName,
            resultFileName,
            apiIdentifier,
            matchSource,
            jobKey,
            jobStatus,
            finishedReview
        },
        stepMetrics: {
            numRows,
            timeStamp
        },
        stepQuickActions: {
            downloadLink,
            jobKey
        }
    }));
}