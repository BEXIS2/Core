import { Api } from '@bexis2/bexis2-core-ui';
import type { TailorEdit } from './types';
import type { ServiceResult } from '$lib/types/types';

export const loadResult = async (datasetId: number, versionId: number): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.get(`/smm/species/ViewTailored?datasetId=${datasetId}&versionId=${versionId}`);
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const submitTailorEdits = async (datasetId: number, versionId: number, payload: TailorEdit[]): Promise<ServiceResult<any>> => {
    try {
        console.log("Applying tailor Edits...");
        console.log("Payload: \n", payload);
        const response = await Api.post(`/smm/species/ApplyTailorEdits?datasetId=${datasetId}&versionId=${versionId}`, payload);

        return { success: true, data: response.data }
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }

}