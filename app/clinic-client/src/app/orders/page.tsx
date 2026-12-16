'use client';

import { useClinicToken } from '@/hooks/use-clinic-token';
import { Order, columns } from './columns';
import CreateOrderForm from '../../components/forms/CreateOrder';
import { DataTable } from './data-table';
import { Button } from '@/components/ui/button';
import { SheetTrigger } from '@/components/ui/sheet';
import { Skeleton } from '@/components/ui/skeleton';
import { orderClient } from '@/lib/api/orderClient';
import { patientClient } from '@/lib/api/patientClient';
import { useEffect, useState } from 'react';
import type { Patient } from '@/lib/api/patientClient';

export default function Orders() {
    const getClinicToken = useClinicToken();
    const [orders, setOrders] = useState<Order[]>([]);
    const [patients, setPatients] = useState<Patient[]>([]);
    const [isLoading, setIsLoading] = useState(true);

    useEffect(() => {
        const controller = new AbortController();

        const loadData = async () => {
            try {
                const token = await getClinicToken();
                controller.signal.throwIfAborted();
                const [loadedOrders, loadedPatients] = await Promise.all([
                    orderClient.getOrders(token, controller.signal),
                    patientClient.getPatients(token, controller.signal),
                ]);

                if (controller.signal.aborted) return;
                setOrders(loadedOrders);
                setPatients(loadedPatients);
            } catch (error) {
                if (!controller.signal.aborted) {
                    console.error('Failed to load orders or patients:', error);
                }
            } finally {
                if (!controller.signal.aborted) setIsLoading(false);
            }
        };

        loadData();

        return () => { controller.abort(); };
    }, [getClinicToken]);

    return (
        <div>
            <header>
                <h1 className="md:text-4x1 p-2 text-center text-3xl font-bold text-secondary-dark-blue">Commandes</h1>
            </header>
            <div className="mx-auto w-4/5 py-2">
                {isLoading ? (
                    <div className="space-y-4 py-4" role="status" aria-label="Chargement des commandes">
                        <div className="flex justify-end">
                            <Skeleton className="h-10 w-[150px]" />
                        </div>
                        <div className="space-y-3 rounded-md border p-4">
                            <Skeleton className="h-8 w-full" />
                            {Array.from({ length: 5 }, (_, index) => (
                                <Skeleton key={index} className="h-10 w-full" />
                            ))}
                        </div>
                        <span className="sr-only">Chargement des commandes...</span>
                    </div>
                ) : (
                    <>
                        <div className="flex flex-row-reverse">
                            <CreateOrderForm
                                patients={patients}
                                sheetTrigger={
                                    <SheetTrigger asChild>
                                        <Button>
                                            Créer
                                        </Button>
                                    </SheetTrigger>
                                }
                            />
                        </div>
                        <DataTable columns={columns} data={orders} />
                    </>
                )}
            </div>
        </div>
    );
}
