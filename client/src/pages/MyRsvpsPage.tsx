import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import type { MyRsvp } from '../types';
import { apiFetch, getErrorMessage } from '../services/api';
import getSessionToken from '../helpers/sessionToken';

export default function MyRsvpsPage() {
    const [events, setEvents] = useState<MyRsvp[] | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [isLoading, setIsLoading] = useState<boolean>(true);

    useEffect(() => {
            const retrieveEvents = async () => {
                try {
                    setError(null);

                    const fetchedEvents = await apiFetch<MyRsvp[]>('/me/rsvps', { token: getSessionToken() });
                    setEvents(fetchedEvents);
                } catch (err) {
                    setError(getErrorMessage(err));
                } finally {
                    setIsLoading(false);
                }
            }

            retrieveEvents();
    }, []);

    if (isLoading) return <p>Loading...</p>;
    if (error || !events) return <p>{error ?? "Something went wrong."}</p>;
    
    return (
        <div>
            <h1>My Rsvps</h1>
            {events.length === 0 ? (
                <div>
                    <p>No RSVPs on this browser yet.</p>
                    <p>(This list is per-browser. Swapping browsers or clearing the cache means that prior access to RSVPs unless you had your session token saved, is lost.)</p>
                </div>
            ) : (
                <ul>
                    {events.map((r) => (
                        <li key={r.event.id}>
                            <h2>
                                <Link to={`/e/${r.event.id}`}>
                                    {r.event.title}
                                </Link>
                            </h2>
                            <p>{r.event.location}</p>
                            <p>{new Date(r.event.startsAt).toLocaleString()}</p>
                            <p>{r.status}</p>
                        </li>
                    ))}
                </ul>

            )}
        </div>
    )
}