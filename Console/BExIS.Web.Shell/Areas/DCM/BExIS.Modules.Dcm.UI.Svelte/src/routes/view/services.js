import { get } from 'svelte/store';
import { Api, errorStore } from '@bexis2/bexis2-core-ui'; // get model for View page

export const getView = async (id, version, tag) => {
	try {
		const response = await Api.get('/dcm/view/load?id=' + id + '&version=' + version + '&tag=' + tag);
		console.log("🚀 ~ getView ~ response:", response)
		return response;
	} catch (error) {
		console.error(error);
		throw get(errorStore);
	}
};

export const getApiDataset = async (id, version, tag ) => {
	try {
 
 let url =	'/api/dataset/'+id;
	if(version >= 0 && (tag === undefined || tag <= 0)){ //load	by version
		url = '/api/dataset/'+id+'/version_number/'+version
	}
	else if(tag >= 0){ //load by tag
		url = '/api/dataset/'+id+'/tag/'+tag
	}

	const response = await Api.get(url);
	return response.data;
		
	} catch (error) {
		console.error(error);
	}
};

export const getCitation = async (id, version, tag) => {
	try {
		const response = await Api.get('/dcm/view/citation?id=' + id+'&version=' + version+'&tag=' + tag);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};

export const getTags = async (id, version) => {
	try {
		const response = await Api.get('/dcm/view/tags?id=' + id+'&version=' + version);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};

export const getVersions = async (id) => {
	try {
		const response = await Api.get('/dcm/view/versions?id=' + id);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};

export const getDeleted = async (id) => {
	try {
		const response = await Api.get('/dcm/view/loaddeleted?id=' + id);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};

export const getCitationText = async (id, version, tag, format, useTags) => {
	try {
  
		let url =	'/api/datasets/'+id;
		
		if(tag >= 0 && (useTags)){ //load by tag
			url = '/api/datasets/'+id+'/tag/'+tag
		}else
			if(version >= 0){ //load	by version
			url = '/api/datasets/'+id+'/version_number/'+version
		}

		const response = await Api.get(`${url}/citations?format=${format}`);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};

export const getCitationOptions = async (id, version, tag ) => {
	try {
		const response = await Api.get(`/dcm/view/getcitationoptions?id=${id}&version=${version}&tag=${tag}`);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};

export const getDataDescription = async (id, version) => {
	try {
		const response = await Api.get(`/dcm/datadescription/Load?id=${id}&version=${version}`);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};


export const downloadZip = async (id, format, version = -1, withFilter = false, withUnits = false, command) => {
	try {
			const config = { responseType: 'blob' }
		 const header = { 'Accept': 'application/json' }

		if(format	=== undefined || format === null || format === ''){
				const response = await Api.post('/dcm/view/downloadZip?id=' + id+'&version=' + version,'',header,config);
			
				return response;
		}
		else
		{
				//console.log("scope:", scope);
				const response = await Api.post('/dcm/view/downloadZip?id=' + id+'&version=' + version+'&format=' + format+'&withFilter=' + withFilter+'&withUnits=' + withUnits, command , header, config);
				return response;
		}
	} catch (error) {
		console.error(error);

		// axios wraps HTTP error responses; extract the real message
		let msg = 'Download failed.';
		if (error?.response) {
			// response is a blob because of responseType: 'blob'
			if (error.response.data instanceof Blob) {
				const text = await error.response.data.text();
				try {
					const json = JSON.parse(text);
					msg = json.Message || json.message || json.error || text;
				} catch {
					msg = text || msg;
				}
			} else {
				msg = error.response.data?.Message || error.response.data?.message || error.response.statusText || msg;
			}
		} else if (error?.message) {
			msg = error.message;
		}

		throw new Error(msg);
	}
};

export const sendRequest = async (id, intention) => {
	try {
		const response = await Api.get('/ddm/RequestsSend/send?id=' + id + '&intention=' + intention);
		return response.data;
	} catch (error) {
		console.error(error);
	}
};



