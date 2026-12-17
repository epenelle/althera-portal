import { API_BASE_URL, clinicFetch, type ClinicTokenProvider } from './config';

interface UploadResponse {
    blobName: string;
    fileName: string;
}

export const fileClient = {
    async uploadScan(getToken: ClinicTokenProvider, file: File, signal?: AbortSignal): Promise<UploadResponse> {
        const ext = file.name.includes('.') ? '.' + file.name.split('.').pop()!.toLowerCase() : '';

        const sasResponse = await clinicFetch(getToken, `${API_BASE_URL}/storage/upload-url?extension=${encodeURIComponent(ext)}`, {
            method: 'GET',
            signal,
        });

        if (!sasResponse.ok) {
            throw new Error(`Failed to get upload URL: ${sasResponse.status}`);
        }

        const { uploadUrl, blobName } = await sasResponse.json() as { uploadUrl: string; blobName: string };

        const uploadResponse = await fetch(uploadUrl, {
            method: 'PUT',
            headers: {
                'x-ms-blob-type': 'BlockBlob',
                'Content-Type': file.type || 'application/octet-stream',
            },
            body: file,
            signal,
        });

        if (!uploadResponse.ok) {
            throw new Error(`Failed to upload file: ${uploadResponse.status}`);
        }

        return { blobName, fileName: file.name };
    },
};
