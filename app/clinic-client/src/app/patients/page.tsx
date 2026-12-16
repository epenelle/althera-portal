'use client';

import { useClinicToken } from '@/hooks/use-clinic-token';
import { patientClient } from '@/lib/api/patientClient';
import { columns } from './columns';
import { CreatePatientForm } from './create-patient';
import { DataTable } from './data-table';
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert';
import { Skeleton } from '@/components/ui/skeleton';
import { useCallback, useEffect, useRef, useState } from 'react';
import type { Patient } from '@/lib/api/patientClient';

export default function Patients() {
    const getClinicToken = useClinicToken();
    const [patients, setPatients] = useState<Patient[]>([]);
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const activeRequest = useRef<AbortController | null>(null);

    const refreshPatients = useCallback(() => {
        activeRequest.current?.abort();
        const controller = new AbortController();
        activeRequest.current = controller;
        getClinicToken()
            .then(token => {
                controller.signal.throwIfAborted();
                return patientClient.getPatients(token, controller.signal);
            })
            .then(data => {
                if (controller.signal.aborted) return;
                setPatients(data);
                setError(null);
                setIsLoading(false);
            })
            .catch(err => {
                if (controller.signal.aborted) return;
                setError(err.message);
                setIsLoading(false);
            });
    }, [getClinicToken]);

    useEffect(() => {
        refreshPatients();
        return () => {
            activeRequest.current?.abort();
            activeRequest.current = null;
        };
    }, [refreshPatients]);

    function handlePatientCreated() {
        // A save may finish after the patient page unmounts during a clinic switch.
        if (activeRequest.current) {
            refreshPatients();
        }
    }

    return (
        <div>
            <header>
                <h1 className="md:text-4x1 p-2 text-center text-3xl font-bold text-foreground">Patients</h1>
            </header>
            <div className="mx-auto w-4/5 py-2">
                <div className="flex flex-row-reverse">
                    <CreatePatientForm onCreated={handlePatientCreated} />
                </div>
                {isLoading && (
                    <div className="space-y-3 rounded-md border p-4" role="status" aria-label="Loading patients">
                        <Skeleton className="h-8 w-full" />
                        <Skeleton  className="aspect-video w-full" />
                        <span className="sr-only">Loading patients...</span>
                    </div>
                )}
                {error && (
                    <Alert variant="destructive" className="my-4">
                        <AlertTitle>Loading error</AlertTitle>
                        <AlertDescription>{error}</AlertDescription>
                    </Alert>
                )}
                {!isLoading && !error && <DataTable columns={columns} data={patients} />}
            </div>
        </div>
    );
}
