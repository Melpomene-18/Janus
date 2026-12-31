
const ADMIN_KEY = "X-Admin-Token";

export function saveAdminToken(eventId: string, token: string): boolean {
    try {
        const rawData = localStorage.getItem(ADMIN_KEY);
        const data: Record<string, string> = rawData ? JSON.parse(rawData) : {};
        data[eventId] = token;
        localStorage.setItem(ADMIN_KEY, JSON.stringify(data));
        return true;
    } catch {
        // Since saving the admin token is dependent on accessing localstorage. Perhaps a state variable could compensate.
        return false;
    }
}

export function getAdminToken(eventId: string): string | null {
    try {
        const rawData = localStorage.getItem(ADMIN_KEY);
        if (!rawData) return null;
        const data: Record<string, string> = JSON.parse(rawData);
        return data[eventId] ?? null;
    } catch {
        return null;
    }
}

export function removeAdminToken(eventId: string): void {
    try {
        const rawData = localStorage.getItem(ADMIN_KEY);
        if (!rawData) return;

        const data: Record<string, string> = JSON.parse(rawData);
        delete data[eventId];

        localStorage.setItem(ADMIN_KEY, JSON.stringify(data));
    } catch {
        // Fails silently.
    }
}