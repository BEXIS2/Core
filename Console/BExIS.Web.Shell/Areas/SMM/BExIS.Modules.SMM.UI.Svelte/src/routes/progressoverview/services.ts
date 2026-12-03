import { Api } from '@bexis2/bexis2-core-ui';
import type { IApiOptions, ServiceResult } from '$lib/types/types';

export const loadDatasetProgress = async (datasetId: number, versionId: number): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.get(`/smm/species/ViewProgress?datasetId=${datasetId}&versionId=${versionId}`);
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
};

export const tailorDataset = async (datasetId: number, versionId: number): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post('/smm/species/Tailor', { datasetId, versionId });
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const genNewMatchFile = async (datasetId: number, versionId: number, apiIdentifier: string): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post('/smm/species/GenNewMatchInputFile', { datasetId, versionId, apiIdentifier });
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const matchNextFile = async (datasetId: number, versionId: number, stepId: number, apiOptions: IApiOptions): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post(`/smm/species/MatchFileByStepId?datasetId=${datasetId}&versionId=${versionId}&stepId=${stepId}`, apiOptions);

        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const deleteStep = async (datasetId: number, versionId: number, stepId: number): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post('/smm/species/DeleteStep', { datasetId, versionId, stepId });
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}

export const markStepFinished = async (datasetId: number, versionId: number, stepId: number): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.post('/smm/species/MarkStepFinished', { datasetId, versionId, stepId });
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
}