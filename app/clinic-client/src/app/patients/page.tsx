'use client';

import { patientClient } from '@/lib/api/patientClient';
import { columns } from './columns';
import { CreatePatientForm } from './create-patient';
import { DataTable } from './data-table';
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert';
import { Skeleton } from '@/components/ui/skeleton';
import { useCallback, useEffect, useRef, useState } from 'react';
import type { Patient } from '@/lib/api/patientClient';

export default function Patients() {
    const [patients, setPatients] = useState<Patient[]>([]);
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const activeRequest = useRef<AbortController | null>(null);

    const refreshPatients = useCallback(() => {
        activeRequest.current?.abort();
        const controller = new AbortController();
        activeRequest.current = controller;
        patientClient.getPatients(controller.signal)
            .then(data => {
                if (!controller.signal.aborted) {
                    setPatients(data);
                    setIsLoading(false);
                }
            })
            .catch(err => {
                if (!controller.signal.aborted) {
                    setError(err instanceof Error ? err.message : 'Failed to load patients');
                    setIsLoading(false);
                }
            });
    }, []);

    useEffect(() => {
        refreshPatients();
        return () => activeRequest.current?.abort();
    }, [refreshPatients]);

    return (
        <div>
            <header>
                <h1 className="md:text-4x1 p-2 text-center text-3xl font-bold text-foreground">Patients</h1>
            </header>
            <div className="mx-auto w-4/5 py-2">
                <div className="flex flex-row-reverse">
                    <CreatePatientForm onCreated={() => {
                        setError(null);
                        refreshPatients();
                    }} />
                </div>
                {isLoading && (
                    <div className="space-y-3 rounded-md border p-4" role="status" aria-label="Chargement des patients">
                        <Skeleton className="h-8 w-full" />
                        {Array.from({ length: 5 }, (_, index) => (
                            <Skeleton key={index} className="h-10 w-full" />
                        ))}
                        <span className="sr-only">Chargement des patients...</span>
                    </div>
                )}
                {error && (
                    <Alert variant="destructive" className="my-4">
                        <AlertTitle>Erreur de chargement</AlertTitle>
                        <AlertDescription>{error}</AlertDescription>
                    </Alert>
                )}
                {!isLoading && (!error || patients.length > 0) && <DataTable columns={columns} data={patients} />}
            </div>
        </div>
    );
}
