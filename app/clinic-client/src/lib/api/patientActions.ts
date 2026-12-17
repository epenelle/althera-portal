import { API_BASE_URL, clinicFetch, type ClinicTokenProvider } from './config';

export interface Patient {
    id: string;
    firstName: string;
    lastName: string;
    fullName: string;
    email: string;
    phone: string;
}

export interface CreatePatientRequest {
    firstName: string;
    lastName: string;
    email: string;
    phone?: string;
}

export async function getPatients(getToken: ClinicTokenProvider, signal?: AbortSignal): Promise<Patient[]> {
    const response = await clinicFetch(getToken, `${API_BASE_URL}/patients`, {
        method: 'GET',
        signal,
    });

    if (!response.ok) {
        throw new Error(`Failed to fetch patients, status: ${response.status}`);
    }

    return response.json();
}

export async function getPatient(getToken: ClinicTokenProvider, id: string, signal?: AbortSignal): Promise<Patient> {
    const response = await clinicFetch(getToken, `${API_BASE_URL}/patients/${encodeURIComponent(id)}`, {
        method: 'GET',
        signal,
    });

    if (!response.ok) {
        throw new Error(`Failed to fetch patient, status: ${response.status}`);
    }

    return response.json();
}

export async function createPatient(getToken: ClinicTokenProvider, createPatientRequest: CreatePatientRequest, signal?: AbortSignal): Promise<Patient> {
    const response = await clinicFetch(getToken, `${API_BASE_URL}/patients`, {
        method: 'POST',
        body: JSON.stringify(createPatientRequest),
        signal,
    });

    if (!response.ok) {
        throw new Error(`Failed to create patient, status: ${response.status}`);
    }

    return response.json();
}
