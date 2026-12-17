'use client';

import { useAuth } from '@clerk/nextjs';
import { useCallback } from 'react';

export function useClinicToken() {
    const { getToken, orgId } = useAuth();

    return useCallback(async () => {
        if (!orgId) {
            throw new Error('Sélectionnez une clinique.');
        }

        const token = await getToken({ organizationId: orgId });
        if (!token) {
            throw new Error('Session expirée. Veuillez vous reconnecter.');
        }

        return token;
    }, [getToken, orgId]);
}
