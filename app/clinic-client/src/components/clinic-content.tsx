'use client';

import { useAuth } from '@clerk/nextjs';
import { Fragment, type ReactNode } from 'react';

export function ClinicContent({ children }: { children: ReactNode }) {
    const { isLoaded, sessionId, orgId } = useAuth();

    if (!isLoaded || !sessionId) {
        return null;
    }

    if (!orgId) {
        return <p className="p-6">Sélectionnez une clinique dans le menu.</p>;
    }

    // Discard loaded records and form state when the active clinic or session changes.
    return <Fragment key={`${sessionId}:${orgId}`}>{children}</Fragment>;
}
