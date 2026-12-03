import { Api } from '@bexis2/bexis2-core-ui';
import type { AcceptNameSpeciesMatchingResult, IApiOptions, ServiceResult, SpeciesMatchingRow } from '$lib/types/types';

export const loadUnmatched = async (datasetId: number, versionId: number): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.get(`/smm/species/ViewUnmatched?datasetId=${datasetId}&versionId=${versionId}`);
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const matchName = async (apiIdentifier: string, inputRow: SpeciesMatchingRow, apiOptions: IApiOptions | null): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post(`/smm/species/MatchName`, { apiIdentifier: apiIdentifier, inputRow: inputRow, apiOptions: apiOptions});
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const matchNameInternal = async (inputRow: SpeciesMatchingRow): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post(`/smm/species/MatchNameInternal`, inputRow);
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const acceptNameMatch = async (datasetId: number, versionId: number, acceptedRow: AcceptNameSpeciesMatchingResult): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post(`/smm/species/AcceptNameMatch`, { datasetId: datasetId, versionId: versionId, acceptedRow: acceptedRow});
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}