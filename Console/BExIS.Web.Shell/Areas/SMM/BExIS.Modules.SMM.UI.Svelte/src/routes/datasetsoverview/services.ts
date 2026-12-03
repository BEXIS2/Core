import type { ServiceResult } from '$lib/types/types';
import { Api } from '@bexis2/bexis2-core-ui';

export const loadSpeciesDatasetsInfo = async (): Promise<ServiceResult<any>> => {
    try {
        const response = await Api.get('/smm/species/GetMyDatasetsJson');
        return { success: true, data: response.data };
    } catch (error: any) {
        const message = error.data?.message || error.message || 'An unknown error occurred';
        return { success: false, error: new Error(message) };
    }
};
