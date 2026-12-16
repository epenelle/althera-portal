import { API_BASE_URL, clinicHeaders } from './config';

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

export async function getPatients(token: string, signal?: AbortSignal): Promise<Patient[]> {
    const response = await fetch(`${API_BASE_URL}/patients`, {
        method: 'GET',
        headers: clinicHeaders(token),
        signal,
    });

    if (!response.ok) {
        throw new Error(`Failed to fetch patients, status: ${response.status}`);
    }

    return response.json();
}

export async function getPatient(id: string, token: string): Promise<Patient> {
    const response = await fetch(`${API_BASE_URL}/patients/${encodeURIComponent(id)}`, {
        method: 'GET',
        headers: clinicHeaders(token),
    });

    if (!response.ok) {
        throw new Error(`Failed to fetch patient, status: ${response.status}`);
    }

    return response.json();
}

export async function createPatient(createPatientRequest: CreatePatientRequest, token: string): Promise<Patient> {
    const response = await fetch(`${API_BASE_URL}/patients`, {
        method: 'POST',
        headers: clinicHeaders(token),
        body: JSON.stringify(createPatientRequest),
    });

    if (!response.ok) {
        throw new Error(`Failed to create patient, status: ${response.status}`);
    }

    return response.json();
}
