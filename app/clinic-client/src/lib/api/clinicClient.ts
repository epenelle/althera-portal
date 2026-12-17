import { createPatient, getPatient, getPatients } from './patientActions';
import { createOrder, getOrders } from './orderActions';
import { fileClient } from './fileClient';
import type { ClinicTokenProvider } from './config';

export function createClinicApi(getClinicToken: ClinicTokenProvider) {
    return {
        patients: {
            getPatients: (signal?: AbortSignal) => getPatients(getClinicToken, signal),
            getPatient: (id: string, signal?: AbortSignal) => getPatient(getClinicToken, id, signal),
            createPatient: (input: Parameters<typeof createPatient>[1], signal?: AbortSignal) => createPatient(getClinicToken, input, signal),
        },
        orders: {
            getOrders: (signal?: AbortSignal) => getOrders(getClinicToken, signal),
            createOrder: (input: Parameters<typeof createOrder>[1], signal?: AbortSignal) => createOrder(getClinicToken, input, signal),
        },
        files: {
            uploadScan: (file: File, signal?: AbortSignal) => fileClient.uploadScan(getClinicToken, file, signal),
        },
    };
}
