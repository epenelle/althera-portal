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

    useEffect(() => {
        const controller = new AbortController();
        getClinicToken()
            .then(token => {
                controller.signal.throwIfAborted();
                return patientClient.getPatients(token, controller.signal);
            })
            .then(data => {
                if (controller.signal.aborted) return;
                setPatients(data);
                setIsLoading(false);
            })
            .catch(err => {
                if (controller.signal.aborted) return;
                setError(err.message);
                setIsLoading(false);
            });
        return () => controller.abort();
    }, [getClinicToken]);

    return (
        <div>
            <header>
                <h1 className="md:text-4x1 p-2 text-center text-3xl font-bold text-foreground">Patients</h1>
            </header>
            <div className="mx-auto w-4/5 py-2">
                <div className="flex flex-row-reverse">
                    <CreatePatientForm />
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
