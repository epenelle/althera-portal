export const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL;

export function clinicHeaders(token: string) {
    return {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`,
    };
}
