let cachedToken: string | null = null;

export default function getSessionToken(): string {
    if (cachedToken) return cachedToken;

    const storageKey = "X-Session-Token";

    try {
        let token = localStorage.getItem(storageKey);

        if (!token) {
        // We append two UUID's together, before replacing all hyphens with an empty string.
        // This is done for more security, rather than any one specific reason. As it is cheap.
        token = (crypto.randomUUID() + crypto.randomUUID()).replaceAll("-","");
        localStorage.setItem(storageKey, token);
        }

        cachedToken = token;
        return token;
    } catch {
        // We can rely on a cachedToken as a fallback if the browser specifically is set to reject cookies.
        // Consequently however, this can only be maintained for the duration of the session.
        cachedToken = (crypto.randomUUID() + crypto.randomUUID()).replaceAll("-","");
        return cachedToken;
    }
}