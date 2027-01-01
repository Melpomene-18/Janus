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

    if (isLoading) {
        return (
            <section className="max-w-xl mx-auto bg-white p-8 rounded-xl border border-stone-200 shadow-sm text-center">
                <p className="text-sm text-stone-500">Loading your RSVPs...</p>
            </section>
        );
    }

    if (error || !events) {
        return (
            <section className="max-w-xl mx-auto bg-white p-6 sm:p-8 rounded-xl border border-stone-200 shadow-sm">
                <div role="alert" className="p-4 text-sm text-red-700 text-center bg-red-100 border border-red-200 rounded-lg">
                    {error ?? "Something went wrong."}
                </div>
            </section>
        );
    }

    return (
        <section className="max-w-xl mx-auto space-y-6">
            <div className="flex items-center justify-between">
                <h1 className="text-2xl font-bold text-stone-900">My RSVPs</h1>
                <Link
                    to="/"
                    className="text-sm font-medium text-orange-600 hover:text-orange-700"
                >
                    + Create Event
                </Link>
            </div>

            {events.length === 0 ? (
                <div className="bg-white p-6 sm:p-8 rounded-xl border border-stone-200 shadow-sm text-center space-y-4">
                    <div className="space-y-1.5">
                        <h2 className="text-base font-semibold text-stone-900">
                            No RSVPs on this browser yet
                        </h2>
                        <p className="text-xs text-stone-500 max-w-md mx-auto leading-relaxed">
                            This list is tied to your current browser. Switching browsers or clearing your cache will clear local access unless you saved your session token.
                        </p>
                    </div>
                    <Link
                        to="/"
                        className="inline-block px-4 py-2 text-sm font-medium text-white bg-orange-600 hover:bg-orange-700 rounded-lg shadow-sm"
                    >
                        Create an Event
                    </Link>
                </div>
            ) : (
                <ul className="space-y-3">
                    {events.map((r) => {
                        const formattedDate = new Date(r.event.startsAt).toLocaleString(undefined, {
                            weekday: 'short',
                            month: 'short',
                            day: 'numeric',
                            hour: 'numeric',
                            minute: '2-digit',
                        });

                        const isGoing = r.status === 'Going';

                        return (
                            <li key={r.event.id}>
                                <Link
                                    to={`/e/${r.event.id}`}
                                    className="block bg-white p-5 rounded-lg border border-stone-300 shadow-sm hover:border-orange-300 hover:shadow group"
                                >
                                    <div className="flex items-start justify-between gap-4">
                                        <div className="space-y-1 min-w-0">
                                            <h2 className="text-base font-semibold text-stone-900 group-hover:text-orange-600 truncate">
                                                {r.event.title}
                                            </h2>
                                            <p className="text-sm text-stone-600">
                                                {formattedDate}
                                            </p>
                                            <p className="text-xs text-stone-500 truncate">
                                                {r.event.location}
                                            </p>
                                        </div>

                                        <span
                                            className={`shrink-0 px-2.5 py-0.5 text-xs font-medium ${
                                                isGoing
                                                    ? 'text-orange-800'
                                                    : 'text-slate-700'
                                            }`}
                                        >
                                            {r.status}
                                        </span>
                                    </div>
                                </Link>
                            </li>
                        );
                    })}
                </ul>
            )}
        </section>
    );
}