'use client';

import { useClinicToken } from '@/hooks/use-clinic-token';
import { patientClient } from '@/lib/api/patientClient';
import { columns } from './columns';
import { CreatePatientForm } from './create-patient';
import { DataTable } from './data-table';
import { useEffect, useState } from 'react';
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
                {isLoading && <div className="text-center p-4">Loading patients...</div>}
                {error && <div className="text-center p-4 text-red-600">Error: {error}</div>}
                {!isLoading && !error && <DataTable columns={columns} data={patients} />}
            </div>
        </div>
    );
}
