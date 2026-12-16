import { API_BASE_URL, clinicHeaders } from './config';

export enum OrderStatus {
    InProgress = 'in_progress',
    Completed = 'completed',
    Cancelled = 'cancelled',
}

export interface Order {
    id: string;
    number: string;
    firstName: string;
    lastName: string;
    dateCreated: Date;
    status: OrderStatus;
}

export async function getOrders(token: string, signal?: AbortSignal): Promise<Order[]> {
    const response = await fetch(`${API_BASE_URL}/orders`, {
        method: 'GET',
        headers: clinicHeaders(token),
        signal,
    });

    if (!response.ok) {
        throw new Error(`Failed to fetch orders, status: ${response.status}`);
    }

    const data = await response.json();

    return data.map((order: any) => ({
        id: order.id,
        number: String(order.orderNumber ?? order.number ?? order.id),
        firstName: order.patient?.firstName ?? '',
        lastName: order.patient?.lastName ?? '',
        dateCreated: new Date(order.dateCreated ?? order.createdAt),
        status: order.status as OrderStatus ?? OrderStatus.InProgress,
    }));
}

export interface CreateOrderRequest {
    patientId: string;
    limb: string;
    side?: string;
    orthoseModelId: string;
    measurements: Record<string, string>;
    scanId?: string;
}

export async function createOrder(order: CreateOrderRequest, token: string): Promise<void> {
    const response = await fetch(`${API_BASE_URL}/orders`, {
        method: 'POST',
        headers: clinicHeaders(token),
        body: JSON.stringify(order),
    });

    if (!response.ok) {
        throw new Error(`Failed to create order, status: ${response.status}`);
    }
}
