'use client';

import { useAuth } from '@clerk/nextjs';
import { useMemo } from 'react';
import { createPatient, getPatient, getPatients } from '@/lib/api/patientActions';
import { createOrder, getOrders } from '@/lib/api/orderActions';
import { fileClient } from '@/lib/api/fileClient';

export function useClinicApi() {
    const { getToken, orgId } = useAuth();

    return useMemo(() => {
        const getClinicToken = async () => {
            if (!orgId) throw new Error('Sélectionnez une clinique.');
            const token = await getToken({ organizationId: orgId });
            if (!token) throw new Error('Session expirée. Veuillez vous reconnecter.');
            return token;
        };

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
    }, [getToken, orgId]);
}
