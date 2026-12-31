const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

// Standard errors are insufficient, so we explicitly extend our error class to account for API errors.
export class ApiError extends Error {
    status: number;
    body: unknown;

    constructor(status: number, body: unknown) {
        super(`API Error: ${status}`);
        this.status = status;
        this.body = body;
    }
}

// RequestInit is an interface which by default backs the settings of a fetch request.
// Things such as method, header, body, etc. Thus we extend it to include our token, which is needed for route validation.
interface FetchOptions extends RequestInit {
    token?: string;
    adminToken?: string;
}

export async function apiFetch<T>(endpoint: string, options: FetchOptions = {}): Promise<T> {
    const { token, adminToken, headers, ...rest } = options;

    const requestHeaders: Record<string, string> = {
        'Content-Type': 'application/json',
        ...(headers as Record<string, string>),
    };

    // Optionally, we may pass either our session token in our options. For simplification
    // We destructure and set them directly in apiFetch.
    if (token) {
        requestHeaders['X-Session-Token'] = token;
    }
    if (adminToken) {
        requestHeaders['X-Admin-Token'] = adminToken;
    }

    const response = await fetch(`${BASE_URL}${endpoint}`, {
        ...rest,
        headers: requestHeaders,
    });

    // Data may not resolve cleanly, thus we evaluate to null in the circumstance that there is an issue.
    const data = await response.json().catch(() => null);

    if (!response.ok) {
        throw new ApiError(response.status, data);
    }

    return data as T;
}

export function getErrorMessage(err: unknown) {
    // When the internet is disrupted, a TypeError is thrown, which means that the
    // code never has the opportunity to become an ApiError, thus we know it's network related.
    // Technically, however, it's not exclusive to it. Thus we log the error in the console too for specificity.
    if (!(err instanceof ApiError)) {
        console.error(err);
        return "Couldn't reach the server. Please try again.";
    }

    const body = err.body as any; // Error body isn't constrained to one format, hence why we call as any.

    // Specifically for object bodies returned by ValidationProblem from our backend.
    if (body?.errors && typeof body.errors === 'object') {
        return Object.values(body.errors).flat().join(', ');
    }

    // Specifically for object bodies returned by Problem from our backend.
    // Detail should return naturally, as we should be defining it, but title is our safe backup.
    if (typeof body?.detail === 'string') {
        return body.detail;
    }
    if (typeof body?.title === 'string') {
        return body.title;
    }

    return "Something went wrong";
}