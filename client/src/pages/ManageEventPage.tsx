import { getAdminToken, removeAdminToken, saveAdminToken } from "../helpers/adminToken";
import { useState, useEffect, useCallback } from 'react';
import { useParams, Link } from 'react-router';
import { ApiError, apiFetch, getErrorMessage } from "../services/api";
import type { ManageData } from "../types";

export default function ManageEventPage() {
    const { id } = useParams() as { id: string };

    const [error, setError] = useState<string | null>(null);
    const [actionError, setActionError] = useState<string | null>(null);
    const [isLoading, setIsLoading] = useState<boolean>(true);
    const [isCheckingIn, setIsCheckingIn] = useState<boolean>(false);
    const [data, setData] = useState<ManageData | null>(null);
    const [adminToken, setAdminToken] = useState<string | null>(null);

    const load = useCallback(async () => {
            if (!adminToken) return; // Will clean up later, optional doesn't equate to null, and null isn't undefined.
            setError(null);

            try {
                const result = await apiFetch<ManageData>(`/events/${id}/manage`, {
                    adminToken: adminToken,
                });
                setData(result);
            } catch (err) {
                setError(getErrorMessage(err));
                if (err instanceof ApiError && (err.status === 403 || err.status === 404)) {
                    removeAdminToken(id);
                    setAdminToken(null);
                }
            } finally {
                setIsLoading(false);
            }
    }, [id, adminToken]);

    const handleAction = async (rsvpId: string) => {
        if (!adminToken) return; // Will clean up later, optional doesn't equate to null, and null isn't undefined.

        setActionError(null);
        setIsCheckingIn(true);

        try {
            await apiFetch<null>(`/events/${id}/checkin/${rsvpId}`, {
                method: 'POST',
                adminToken: adminToken
            });
            await load();
        } catch (err) {
            setActionError(getErrorMessage(err));
            if (err instanceof ApiError && (err.status === 403 || err.status === 404)) {
                removeAdminToken(id);
                setAdminToken(null);
            }
        } finally {
            setIsCheckingIn(false);
        }
    }

    useEffect(() => {
        const run = () => {
            const admin = window.location.hash.slice(1);
            if (admin) {
                saveAdminToken(id, admin);
                history.replaceState(null, '', window.location.pathname);
            }
            const token = admin || getAdminToken(id);
            setAdminToken(token);

            if (!token) {
                setError("This page needs the admin link.");
                setIsLoading(false);
                return;
            }
        }

        run();
    }, [id]);

    useEffect(() => {
        if (adminToken) load();
    }, [adminToken, load]);
    
    if (isLoading) return <p>Loading...</p>;
    if (error || !data) return <p>{error}</p>;

    const goingCount = data.rsvps.filter(r => r.status === "Going").length;
    const waitlistedCount = data.rsvps.filter(r => r.status === "Waitlisted").length;
    const checkedInCount = data.rsvps.filter(r => r.checkedInAt).length;

    return (
        <div>
            <h1>Manage Event</h1>
            <div>
                <h2>
                    <Link to={`/e/${id}`}>
                        {data.title}
                    </Link>
                </h2>
                <p>{data.location}</p>
                <p>{new Date(data.startsAt).toLocaleString()}</p>
            </div>
            <div>
                <h2>Relevant Counts:</h2>
                <p>Going: {goingCount} / {data.capacity}</p>
                <p>Waitlisted: {waitlistedCount}</p>
                <p>Checked In: {checkedInCount} / {goingCount}</p>
            </div>
            <div>
                <h2>Attendee List:</h2>
                <ul>
                    {data.rsvps.map((r) => (
                    <li key={r.id}>
                        <p>{r.displayName}</p>
                        {r.email && <p>{r.email}</p>}
                        <p>{r.status}</p>
                        {r.checkedInAt ? (
                            <p>Checked in at {new Date(r.checkedInAt).toLocaleTimeString()}</p>
                        ) : r.status === "Going" ? (
                            <button type="button" onClick={() => handleAction(r.id)} disabled={isCheckingIn || !adminToken}>
                                Check In
                            </button>
                        ) : null}
                    </li>
                    ))}
                </ul>
                <p>{actionError}</p>
            </div>
        </div>
    );
}