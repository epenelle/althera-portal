'use client';

import CreateOrderForm from '@/components/forms/CreateOrder';
import { Button } from '@/components/ui/button';
import { SheetTrigger } from '@/components/ui/sheet';
import { Skeleton } from '@/components/ui/skeleton';
import { useClinicToken } from '@/hooks/use-clinic-token';
import { patientClient } from '@/lib/api/patientClient';
import { useEffect, useState } from 'react';
import type { Patient } from '@/lib/api/patientClient';

export default function Home() {
    const getClinicToken = useClinicToken();
    const [patients, setPatients] = useState<Patient[]>([]);
    const [isLoading, setIsLoading] = useState(true);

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
                console.error('Failed to load patients:', err);
                setIsLoading(false);
            });
        return () => controller.abort();
    }, [getClinicToken]);

    return (
        <div>
            <header>
                <div className="mx-auto w-4/5 p-6">
                    <h1 className="md:text-4x1 p-2 text-center text-3xl font-bold text-foreground">Accueil</h1>
                </div>
            </header>
            <main>
                <div className="mx-auto mt-4 grid h-40 w-4/5 gap-6 sm:grid-cols-1 md:grid-cols-2 lg:grid-cols-3">
                    {/* TODO : Not sure we should display a loading state here. We should only load patients when needed. */}
                    {isLoading ? (
                        <div className="flex items-center justify-center" role="status" aria-label="Chargement des patients">
                            <Skeleton className="h-10 w-48" />
                            <span className="sr-only">Chargement des patients...</span>
                        </div>
                    ) : (
                        <CreateOrderForm
                            patients={patients}
                            sheetTrigger={
                                <SheetTrigger asChild>
                                    <Button className="h-full text-base">
                                        Créer une commande
                                    </Button>
                                </SheetTrigger>
                            }
                        />
                    )}
                </div>
            </main>
        </div>
    );
}

