export const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL;

export type ClinicTokenProvider = () => Promise<string>;

export async function clinicFetch(
    getClinicToken: ClinicTokenProvider,
    input: RequestInfo | URL,
    init: RequestInit = {},
) {
    const token = await getClinicToken();
    const headers = new Headers(init.headers);
    headers.set('Authorization', `Bearer ${token}`);
    if (init.body) headers.set('Content-Type', 'application/json');
    return fetch(input, { ...init, headers });
}

