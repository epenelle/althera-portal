'use client';

import { useAuth } from '@clerk/nextjs';
import { useMemo } from 'react';
import { createClinicApi } from '@/lib/api/clinicClient';

export function useClinicApi() {
    const { getToken, orgId } = useAuth();

    return useMemo(() => {
        const getClinicToken = async () => {
            if (!orgId) throw new Error('Sélectionnez une clinique.');
            const token = await getToken({ organizationId: orgId });
            if (!token) throw new Error('Session expirée. Veuillez vous reconnecter.');
            return token;
        };

        return createClinicApi(getClinicToken);
    }, [getToken, orgId]);
}
